using EnglishSchool.Modules.Catalogue.Contracts;
using EnglishSchool.Modules.Catalogue.Domain;
using Microsoft.EntityFrameworkCore;

namespace EnglishSchool.Modules.Catalogue.Infrastructure;

/// <summary>Catalogue's public contract. Reads only published or retired versions.</summary>
internal sealed class CatalogueModuleApi(CatalogueModuleDbContext db) : ICatalogueModule
{
    public async Task<PublishedOutline?> GetPublishedOutlineAsync(Guid courseVersionId, CancellationToken cancellationToken)
    {
        var version = await db.CourseVersions.AsNoTracking()
            .Include(v => v.Modules).ThenInclude(m => m.Items)
            .AsSplitQuery()
            .SingleOrDefaultAsync(v => v.Id == courseVersionId
                && (v.Status == VersionStatus.Published || v.Status == VersionStatus.Retired), cancellationToken);

        if (version is null)
        {
            return null;
        }

        var title = await db.Courses.AsNoTracking().Where(c => c.Id == version.CourseId).Select(c => c.Title)
            .SingleAsync(cancellationToken);
        return ToOutline(version, title);
    }

    public Task<Guid?> GetCurrentVersionIdAsync(Guid courseId, CancellationToken cancellationToken) =>
        db.CourseVersions.AsNoTracking()
            .Where(v => v.CourseId == courseId && v.Status == VersionStatus.Published)
            .OrderByDescending(v => v.Number)
            .Select(v => (Guid?)v.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PublishedItem?> GetItemAsync(Guid itemId, CancellationToken cancellationToken)
    {
        var versionId = await (
                from item in db.LessonItems
                join module in db.Modules on item.ModuleId equals module.Id
                join version in db.CourseVersions on module.CourseVersionId equals version.Id
                where item.Id == itemId
                    && (version.Status == VersionStatus.Published || version.Status == VersionStatus.Retired)
                select (Guid?)version.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (versionId is null)
        {
            return null;
        }

        var outline = await GetPublishedOutlineAsync(versionId.Value, cancellationToken);
        return outline?.Modules.SelectMany(m => m.Items).Single(i => i.Id == itemId);
    }

    private static PublishedOutline ToOutline(CourseVersion version, string courseTitle)
    {
        // Position counts through the whole course, so "AfterPrevious" has one meaning across modules.
        var position = 0;
        var modules = version.Modules.Select(m => new PublishedModule(
            m.Id,
            m.Week,
            m.Title,
            m.Items.Select(i => new PublishedItem(
                i.Id, version.Id, m.Id, position++, i.Type.ToString(), i.Title, i.IsGraded, i.IsFreePreview,
                i.EstimatedMinutes, i.DueOffsetDays, i.UnlockRule.Kind.ToString(), i.UnlockRule.Days, i.MediaId,
                i.BodyHtml)).ToList())).ToList();

        return new PublishedOutline(
            version.Id, version.CourseId, courseTitle, version.Number, version.Status.ToString(),
            version.PublishedAt ?? throw new InvalidOperationException("A published version has a publish time."),
            modules);
    }
}
