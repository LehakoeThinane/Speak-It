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
    string CourseTitle,
    string Status,
    DateTimeOffset EnrolledAt,
    DateTimeOffset? TrialEndsAt,
    DateTimeOffset? AccessUntil,
    DateTimeOffset? EndedAt,
    bool HasAccess);

/// <summary>The learner's course outline with what they may open now (D4). Lesson content is fetched per item.</summary>
public sealed record EnrolmentOutline(EnrolmentDto Enrolment, IReadOnlyList<OutlineModule> Modules);

public sealed record OutlineModule(Guid Id, int Week, string Title, IReadOnlyList<OutlineEntry> Items);

/// <summary><see cref="Access"/> is Open, Preview or Locked; <see cref="LockReason"/> says why.</summary>
public sealed record OutlineEntry(
    Guid Id,
    string Type,
    string Title,
    int EstimatedMinutes,
    bool IsGraded,
    string Access,
    string LockReason,
    DateTimeOffset? OpensAt,
    DateTimeOffset? DueAt);

/// <summary>One lesson item's content, returned only when the learner may open it.</summary>
public sealed record LessonContent(
    Guid Id,
    Guid EnrolmentId,
    string Type,
    string Title,
    int EstimatedMinutes,
    string? BodyHtml,
    Guid? MediaId,
    DateTimeOffset? DueAt);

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

        return await ToDtoAsync(enrolment, now, ct);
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
        var result = new List<EnrolmentDto>(list.Count);
        foreach (var enrolment in list)
        {
            result.Add(await ToDtoAsync(enrolment, now, ct));
        }

        return result;
    }

    /// <summary>The pinned version's outline with each item's access state. Progress arrives with Learning (step 3).</summary>
    public async Task<Result<EnrolmentOutline>> GetOutlineAsync(Guid enrolmentId, CancellationToken ct)
    {
        if (await FindVisibleAsync(enrolmentId, ct) is not { } enrolment)
        {
            return EnrolmentErrors.EnrolmentNotFound;
        }

        var outline = await catalogue.GetPublishedOutlineAsync(enrolment.CourseVersionId, ct);
        if (outline is null)
        {
            return EnrolmentErrors.EnrolmentNotFound;
        }

        var now = timeProvider.GetUtcNow();
        var states = Evaluate(enrolment, outline, now).ToDictionary(s => s.ItemId);
        var modules = outline.Modules.Select(m => new OutlineModule(m.Id, m.Week, m.Title, m.Items.Select(i =>
        {
            var state = states[i.Id];
            return new OutlineEntry(i.Id, i.Type, i.Title, i.EstimatedMinutes, i.IsGraded, state.Kind.ToString(),
                state.Reason.ToString(), state.OpensAt, state.DueAt);
        }).ToList())).ToList();

        return new EnrolmentOutline(Dto(enrolment, outline.CourseTitle, now), modules);
    }

    /// <summary>Opens one lesson item, if the unlock rules allow it right now.</summary>
    public async Task<Result<LessonContent>> GetItemAsync(Guid enrolmentId, Guid itemId, CancellationToken ct)
    {
        if (await FindVisibleAsync(enrolmentId, ct) is not { } enrolment)
        {
            return EnrolmentErrors.EnrolmentNotFound;
        }

        var outline = await catalogue.GetPublishedOutlineAsync(enrolment.CourseVersionId, ct);
        var item = outline?.Modules.SelectMany(m => m.Items).SingleOrDefault(i => i.Id == itemId);
        if (outline is null || item is null)
        {
            return EnrolmentErrors.ItemNotFound;
        }

        var state = Evaluate(enrolment, outline, timeProvider.GetUtcNow()).Single(s => s.ItemId == itemId);
        if (!state.CanOpen)
        {
            return EnrolmentErrors.ItemLocked;
        }

        return new LessonContent(item.Id, enrolment.Id, item.Type, item.Title, item.EstimatedMinutes, item.BodyHtml,
            item.MediaId, state.DueAt);
    }

    /// <summary>
    /// An enrolment the caller may see: on their account (query filter), and either they hold the account or it is
    /// their own. Everything else is "not found".
    /// </summary>
    private async Task<Domain.Enrolment?> FindVisibleAsync(Guid enrolmentId, CancellationToken ct)
    {
        if (caller.AccountId is not { } accountId || caller.UserId is not { } userId)
        {
            return null;
        }

        var enrolment = await db.Enrolments.AsNoTracking().SingleOrDefaultAsync(e => e.Id == enrolmentId, ct);
        if (enrolment is null || enrolment.LearnerUserId == userId)
        {
            return enrolment;
        }

        var members = await identity.GetAccountMembersAsync(accountId, ct);
        return members?.HolderUserId == userId ? enrolment : null;
    }

    private static IReadOnlyList<ItemAccessState> Evaluate(Domain.Enrolment enrolment, PublishedOutline outline, DateTimeOffset now) =>
        ItemAccess.Evaluate(
            enrolment,
            outline.Modules.SelectMany(m => m.Items)
                .Select(i => new OutlineItem(i.Id, i.Position, i.IsFreePreview, i.UnlockKind, i.UnlockDays, i.DueOffsetDays))
                .ToList(),
            new HashSet<Guid>(), // completed items come from Learning in step 3
            now);

    private async Task<EnrolmentDto> ToDtoAsync(Domain.Enrolment e, DateTimeOffset now, CancellationToken ct)
    {
        var outline = await catalogue.GetPublishedOutlineAsync(e.CourseVersionId, ct);
        return Dto(e, outline?.CourseTitle ?? string.Empty, now);
    }

    private static EnrolmentDto Dto(Domain.Enrolment e, string courseTitle, DateTimeOffset now) => new(
        e.Id, e.LearnerId, e.CourseId, e.CourseVersionId, courseTitle, e.Status.ToString(), e.EnrolledAt, e.TrialEndsAt,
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

        enrolments.MapGet("/{enrolmentId:guid}/outline", async (Guid enrolmentId, EnrolmentHandler handler, CancellationToken ct) =>
                (await handler.GetOutlineAsync(enrolmentId, ct)).Match(outline => TypedResults.Ok(outline)))
            .WithName("GetEnrolmentOutline")
            .WithSummary("The enrolled course's outline with what the learner may open now")
            .Produces<EnrolmentOutline>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        enrolments.MapGet("/{enrolmentId:guid}/items/{itemId:guid}", async (
                Guid enrolmentId, Guid itemId, EnrolmentHandler handler, CancellationToken ct) =>
                (await handler.GetItemAsync(enrolmentId, itemId, ct)).Match(item => TypedResults.Ok(item)))
            .WithName("GetLessonItem")
            .WithSummary("One lesson item's content, if it is open")
            .Produces<LessonContent>()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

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
