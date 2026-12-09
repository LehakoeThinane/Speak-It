using EnglishSchool.Modules.Enrolment.Contracts;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Enrolment.Infrastructure;

/// <summary>
/// Enrolment's public contract. Callers pass a learner they have already checked belongs to the caller, so the
/// account filter is lifted and the lookup is by learner ID only.
/// </summary>
internal sealed class EnrolmentModuleApi(EnrolmentModuleDbContext db, TimeProvider timeProvider) : IEnrolmentModule
{
    public async Task<EnrolmentInfo?> GetEnrolmentAsync(Guid learnerId, Guid courseVersionId, CancellationToken cancellationToken)
    {
        var enrolment = await db.Enrolments.IgnoreQueryFilters().AsNoTracking()
            .Where(e => e.LearnerId == learnerId && e.CourseVersionId == courseVersionId)
            .OrderByDescending(e => e.EnrolledAt)
            .FirstOrDefaultAsync(cancellationToken);
        return enrolment is null ? null : ToInfo(enrolment, timeProvider.GetUtcNow());
    }

    public async Task<IReadOnlyList<EnrolmentInfo>> GetEnrolmentsAsync(Guid learnerId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var enrolments = await db.Enrolments.IgnoreQueryFilters().AsNoTracking()
            .Where(e => e.LearnerId == learnerId)
            .OrderByDescending(e => e.EnrolledAt)
            .ToListAsync(cancellationToken);
        return enrolments.Select(e => ToInfo(e, now)).ToList();
    }

    internal static EnrolmentInfo ToInfo(Domain.Enrolment e, DateTimeOffset now) => new(
        e.Id, e.AccountId, e.LearnerId, e.CourseId, e.CourseVersionId, e.Status.ToString(), e.EnrolledAt, e.AccessUntil,
        e.HasAccess(now));
}
