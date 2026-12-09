using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.Modules.Catalogue.Features.Shared;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.Modules.Media.Contracts;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Persistence;
using EnglishSchool.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Catalogue.Features.Versions;

/// <summary>
/// The one path every change to a version takes: load the whole aggregate, check the caller's ETag (D9), apply the
/// domain operation, write an audit entry and save in one transaction. A stale ETag, or another save in between,
/// gives <see cref="CatalogueErrors.VersionChanged"/> and nothing is written.
/// </summary>
internal sealed class VersionWriter(
    CatalogueModuleDbContext db, IMediaModule media, ICurrentAccount caller, TimeProvider timeProvider)
{
    public static Task<CourseVersion?> LoadAsync(CatalogueModuleDbContext db, Guid versionId, CancellationToken ct) =>
        db.CourseVersions
            .Include(v => v.Modules).ThenInclude(m => m.Items)
            .AsSplitQuery()
            .SingleOrDefaultAsync(v => v.Id == versionId, ct);

    /// <summary>Which of the version's videos Media reports as Ready.</summary>
    public static async Task<IReadOnlySet<Guid>> ReadyVideosAsync(IMediaModule media, CourseVersion version, CancellationToken ct)
    {
        var ids = version.VideoMediaIds();
        if (ids.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var videos = await media.GetVideosAsync(ids, ct);
        return videos.Values.Where(v => v.IsReady).Select(v => v.Id).ToHashSet();
    }

    /// <param name="versionId">The version to change.</param>
    /// <param name="ifMatch">The row version the caller last saw; required.</param>
    /// <param name="action">Audit action, e.g. <c>catalogue.module_added</c>.</param>
    /// <param name="change">The domain operation: (version, now, userId, ready video IDs) → result.</param>
    /// <param name="details">Small audit details (IDs, field names); never content.</param>
    /// <param name="ct">Cancellation.</param>
    public async Task<Result<CourseVersionDetail>> ChangeAsync(
        Guid versionId,
        uint? ifMatch,
        string action,
        Func<CourseVersion, DateTimeOffset, Guid, IReadOnlySet<Guid>, Result> change,
        object? details,
        CancellationToken ct)
    {
        if (ifMatch is null)
        {
            return CatalogueErrors.IfMatchRequired;
        }

        var version = await LoadAsync(db, versionId, ct);
        if (version is null)
        {
            return CatalogueErrors.VersionNotFound;
        }

        if (version.RowVersion != ifMatch)
        {
            return CatalogueErrors.VersionChanged;
        }

        var userId = caller.UserId ?? throw new InvalidOperationException("Authoring needs a signed-in user.");
        var now = timeProvider.GetUtcNow();
        var readyVideos = await ReadyVideosAsync(media, version, ct);
        var result = change(version, now, userId, readyVideos);
        if (result.IsFailure)
        {
            return result.Error;
        }

        db.AuditLog.Add(AuditEntry.Create(userId, action, "course_version", version.Id, details, now));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return CatalogueErrors.VersionChanged;
        }

        return version.ToDetail(await ReadyVideosAsync(media, version, ct));
    }
}
