using EnglishSchool.Modules.Catalogue.Contracts;
using EnglishSchool.Modules.Enrolment.Domain;
using EnglishSchool.Modules.Enrolment.Infrastructure;
using EnglishSchool.Modules.Identity.Contracts;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Endpoints;
using EnglishSchool.SharedKernel.Persistence;
using EnglishSchool.SharedKernel.Results;
using EnglishSchool.SharedKernel.Validation;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace EnglishSchool.Modules.Enrolment.Features;

/// <summary>Start a free trial for one of your learners on a course.</summary>
public sealed record StartTrialRequest(Guid LearnerId, Guid CourseId);

/// <summary>
/// An enrolment as its account sees it. <see cref="Status"/> is "Trial" or "Ended"; <see cref="HasAccess"/> is
/// worked out at the time of the request.
/// </summary>
public sealed record EnrolmentDto(
    Guid Id,
    Guid LearnerId,
    Guid CourseId,
    Guid CourseVersionId,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? TrialEndsAt,
    DateTimeOffset? AccessUntil,
    DateTimeOffset? EndedAt,
    bool HasAccess);

internal sealed class StartTrialValidator : AbstractValidator<StartTrialRequest>
{
    public StartTrialValidator()
    {
        RuleFor(r => r.LearnerId).NotEmpty().WithErrorCode("enrolment.learner_required");
        RuleFor(r => r.CourseId).NotEmpty().WithErrorCode("enrolment.course_required");
    }
}

internal sealed class EnrolmentHandler(
    EnrolmentModuleDbContext db,
    IIdentityModule identity,
    ICatalogueModule catalogue,
    ICurrentAccount caller,
    TimeProvider timeProvider,
    IOptions<EnrolmentOptions> options)
{
    /// <summary>
    /// The one client call that may grant access (Stage 3 plan, D1): a free trial, started by the account holder for
    /// one of their own learners, once per holder (D2), on the course's current published version (D3).
    /// </summary>
    public async Task<Result<EnrolmentDto>> StartTrialAsync(StartTrialRequest request, CancellationToken ct)
    {
        if (caller.AccountId is not { } accountId || caller.UserId is not { } userId)
        {
            return EnrolmentErrors.HolderOnly;
        }

        var members = await identity.GetAccountMembersAsync(accountId, ct);
        if (members is null || members.HolderUserId != userId)
        {
            return EnrolmentErrors.HolderOnly;
        }

        var learner = members.Learners.SingleOrDefault(l => l.LearnerId == request.LearnerId);
        if (learner is null)
        {
            return EnrolmentErrors.LearnerNotFound;
        }

        if (await catalogue.GetCurrentVersionIdAsync(request.CourseId, ct) is not { } versionId)
        {
            return EnrolmentErrors.CourseNotAvailable;
        }

        if (await db.Enrolments.AnyAsync(e => e.LearnerId == learner.LearnerId && e.CourseId == request.CourseId
                && e.Status != EnrolmentStatus.Ended, ct))
        {
            return EnrolmentErrors.AlreadyEnrolled;
        }

        if (await db.TrialClaims.AnyAsync(c => c.HolderUserId == userId, ct))
        {
            return EnrolmentErrors.TrialUsed;
        }

        var now = timeProvider.GetUtcNow();
        var enrolment = Domain.Enrolment.StartTrial(
            accountId, learner.LearnerId, learner.UserId, request.CourseId, versionId, userId, now,
            TimeSpan.FromDays(options.Value.TrialDays));
        db.Enrolments.Add(enrolment);
        db.TrialClaims.Add(TrialClaim.For(enrolment));
        db.AuditLog.Add(AuditEntry.Create(userId, "enrolment.trial_started", "enrolment", enrolment.Id,
            new { learnerId = learner.LearnerId, courseId = request.CourseId, courseVersionId = versionId }, now));

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } unique)
        {
            // Two requests at once: the database's unique indexes decide, and the loser gets the same answer as a repeat.
            return unique.ConstraintName == "ux_enrolments_open_learner_course"
                ? EnrolmentErrors.AlreadyEnrolled
                : EnrolmentErrors.TrialUsed;
        }

        return ToDto(enrolment, now);
    }

    /// <summary>
    /// The caller's enrolments: an account holder sees every learner's on their account; a child (or any learner who
    /// isn't the holder) sees only their own.
    /// </summary>
    public async Task<IReadOnlyList<EnrolmentDto>> ListAsync(CancellationToken ct)
    {
        if (caller.AccountId is not { } accountId || caller.UserId is not { } userId)
        {
            return [];
        }

        var members = await identity.GetAccountMembersAsync(accountId, ct);
        var query = db.Enrolments.AsNoTracking(); // already limited to the caller's account
        if (members?.HolderUserId != userId)
        {
            query = query.Where(e => e.LearnerUserId == userId);
        }

        var now = timeProvider.GetUtcNow();
        var list = await query.OrderByDescending(e => e.EnrolledAt).ToListAsync(ct);
        return list.Select(e => ToDto(e, now)).ToList();
    }

    private static EnrolmentDto ToDto(Domain.Enrolment e, DateTimeOffset now) => new(
        e.Id, e.LearnerId, e.CourseId, e.CourseVersionId, e.Status.ToString(), e.EnrolledAt, e.TrialEndsAt,
        e.AccessUntil, e.EndedAt, e.HasAccess(now));
}

internal static class EnrolmentEndpoints
{
    public static void MapEnrolmentEndpoints(this IEndpointRouteBuilder enrolments)
    {
        enrolments.MapGet("/", async (EnrolmentHandler handler, CancellationToken ct) =>
                TypedResults.Ok(await handler.ListAsync(ct)))
            .WithName("ListEnrolments")
            .WithSummary("Your enrolments (a guardian sees each child's; a child sees their own)");

        enrolments.MapPost("/trials", async (StartTrialRequest request, EnrolmentHandler handler, CancellationToken ct) =>
                (await handler.StartTrialAsync(request, ct)).Match(dto =>
                    TypedResults.Created($"/api/v1/enrolments/{dto.Id}", dto)))
            .WithValidation<StartTrialRequest>()
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .WithName("StartTrial")
            .WithSummary("Start the account's one free trial for a learner on a course")
            .Produces<EnrolmentDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
