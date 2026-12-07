using EnglishSchool.Modules.Identity.Domain;
using EnglishSchool.Modules.Identity.Infrastructure;
using EnglishSchool.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Identity.Features.GetLearner;

/// <summary>
/// Reads a learner through the account filter. A learner on another account is indistinguishable from one that
/// doesn't exist: both are 404, so IDs can't be probed.
/// </summary>
internal sealed class GetLearnerHandler(IdentityModuleDbContext db, TimeProvider timeProvider)
{
    public async Task<Result<LearnerResponse>> HandleAsync(Guid learnerId, CancellationToken cancellationToken)
    {
        var row = await db.Learners.AsNoTracking()
            .Where(l => l.Id == learnerId)
            .Join(db.Accounts, l => l.AccountId, a => a.Id, (l, a) => new { Learner = l, a.CountryCode })
            .Join(db.Users, x => x.Learner.UserId, u => u.Id, (x, u) => new { x.Learner, x.CountryCode, u.UserName, u.Kind })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return IdentityErrors.LearnerNotFound;
        }

        var country = await db.CountryRules.AsNoTracking().SingleAsync(c => c.CountryCode == row.CountryCode, cancellationToken);
        var l = row.Learner;
        return new LearnerResponse(
            l.Id,
            l.DisplayName,
            l.BirthYear,
            l.IsMinorIn(country, timeProvider.GetUtcNow()),
            l.SignInType.ToString(),
            row.Kind == UserKind.Child ? row.UserName : null,
            l.CreatedAt);
    }
}
