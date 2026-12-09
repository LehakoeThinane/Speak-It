using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.Modules.Catalogue.Features.Shared;
using EnglishSchool.Modules.Catalogue.Features.Versions;
using EnglishSchool.Modules.Catalogue.Infrastructure;
using EnglishSchool.Modules.Media.Contracts;
using EnglishSchool.SharedKernel.Audit;
using EnglishSchool.SharedKernel.Persistence;
using EnglishSchool.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EnglishSchool.Modules.Catalogue.Features.Courses;

/// <summary>Courses and starting new versions. Each change is audited in the same save.</summary>
internal sealed class CourseHandler(
    CatalogueModuleDbContext db, IMediaModule media, ICurrentAccount caller, TimeProvider timeProvider)
{
    private Guid UserId => caller.UserId ?? throw new InvalidOperationException("Authoring needs a signed-in user.");

    public async Task<IReadOnlyList<CourseListItem>> ListAsync(CancellationToken ct)
    {
        var courses = await db.Courses.AsNoTracking().OrderBy(c => c.Title).ToListAsync(ct);
        var versions = await db.CourseVersions.AsNoTracking().ToListAsync(ct);
        var byCourse = versions.ToLookup(v => v.CourseId);

        return courses.Select(c =>
        {
            var own = byCourse[c.Id].ToList();
            var open = own.FirstOrDefault(v => v.Status is VersionStatus.Draft or VersionStatus.InReview);
            var live = own.Where(v => v.Status == VersionStatus.Published).MaxBy(v => v.Number);
            return new CourseListItem(c.Id, c.TrackId, c.Level.ToString(), c.Slug, c.Title, c.UpdatedAt,
                open?.ToSummary(), live?.ToSummary());
        }).ToList();
    }

    public async Task<Result<CourseDetail>> GetAsync(Guid courseId, CancellationToken ct)
    {
        var course = await db.Courses.AsNoTracking().SingleOrDefaultAsync(c => c.Id == courseId, ct);
        if (course is null)
        {
            return CatalogueErrors.CourseNotFound;
        }

        var versions = await db.CourseVersions.AsNoTracking().Where(v => v.CourseId == courseId).ToListAsync(ct);
        return course.ToDetail(versions);
    }

    public async Task<Result<CreateCourseResponse>> CreateAsync(CreateCourseRequest request, CancellationToken ct)
    {
        if (!await db.Tracks.AnyAsync(t => t.Id == request.TrackId, ct))
        {
            return CatalogueErrors.TrackUnknown;
        }

        if (await db.Courses.AnyAsync(c => c.Slug == request.Slug, ct))
        {
            return CatalogueErrors.SlugTaken;
        }

        var now = timeProvider.GetUtcNow();
        var created = Course.Create(
            request.TrackId, Enum.Parse<CefrLevel>(request.Level), request.Slug, request.Title, request.Summary ?? "", now);
        if (created.IsFailure)
        {
            return created.Error;
        }

        var course = created.Value;
        var draft = CourseVersion.CreateFirst(course.Id, UserId, now);
        db.Courses.Add(course);
        db.CourseVersions.Add(draft);
        db.AuditLog.Add(AuditEntry.Create(UserId, "catalogue.course_created", "course", course.Id, new { course.Slug }, now));

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (IsUniqueViolation(e))
        {
            return CatalogueErrors.SlugTaken; // lost a race with another admin
        }

        return new CreateCourseResponse(course.ToDetail([draft]), draft.Id);
    }

    /// <summary>Changes the course's details if <paramref name="ifMatch"/> is still its row version.</summary>
    public async Task<Result<CourseDetail>> UpdateAsync(Guid courseId, uint? ifMatch, UpdateCourseRequest request, CancellationToken ct)
    {
        if (ifMatch is null)
        {
            return CatalogueErrors.IfMatchRequired;
        }

        var course = await db.Courses.SingleOrDefaultAsync(c => c.Id == courseId, ct);
        if (course is null)
        {
            return CatalogueErrors.CourseNotFound;
        }

        if (course.RowVersion != ifMatch)
        {
            return CatalogueErrors.CourseChanged;
        }

        if (!await db.Tracks.AnyAsync(t => t.Id == request.TrackId, ct))
        {
            return CatalogueErrors.TrackUnknown;
        }

        var now = timeProvider.GetUtcNow();
        course.Update(request.TrackId, Enum.Parse<CefrLevel>(request.Level), request.Title, request.Summary ?? "", now);
        db.AuditLog.Add(AuditEntry.Create(UserId, "catalogue.course_updated", "course", course.Id, null, now));
        try
        {
            await db.SaveChangesAsync(ct); // xmin is checked again here, so a save in between is caught too
        }
        catch (DbUpdateConcurrencyException)
        {
            return CatalogueErrors.CourseChanged;
        }

        var versions = await db.CourseVersions.AsNoTracking().Where(v => v.CourseId == courseId).ToListAsync(ct);
        return course.ToDetail(versions);
    }

    /// <summary>"New version": copies the newest published version into a draft numbered after every existing one.</summary>
    public async Task<Result<CourseVersionDetail>> NewVersionAsync(Guid courseId, CancellationToken ct)
    {
        if (!await db.Courses.AnyAsync(c => c.Id == courseId, ct))
        {
            return CatalogueErrors.CourseNotFound;
        }

        var statuses = await db.CourseVersions.Where(v => v.CourseId == courseId)
            .Select(v => new { v.Id, v.Number, v.Status }).ToListAsync(ct);
        if (statuses.Any(v => v.Status is VersionStatus.Draft or VersionStatus.InReview))
        {
            return CatalogueErrors.OpenVersionExists;
        }

        var latestPublished = statuses.Where(v => v.Status == VersionStatus.Published).MaxBy(v => v.Number);
        if (latestPublished is null)
        {
            return CatalogueErrors.NoPublishedVersion;
        }

        var source = await db.CourseVersions.AsNoTracking()
            .Include(v => v.Modules).ThenInclude(m => m.Items)
            .AsSplitQuery()
            .SingleAsync(v => v.Id == latestPublished.Id, ct);

        var now = timeProvider.GetUtcNow();
        var draft = CourseVersion.CreateDraftFrom(source, statuses.Max(v => v.Number) + 1, UserId, now);
        if (draft.IsFailure)
        {
            return draft.Error;
        }

        db.CourseVersions.Add(draft.Value);
        db.AuditLog.Add(AuditEntry.Create(UserId, "catalogue.version_created", "course_version", draft.Value.Id,
            new { courseId, fromVersionId = source.Id }, now));

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (IsUniqueViolation(e))
        {
            return CatalogueErrors.OpenVersionExists; // another admin started one at the same moment
        }

        return draft.Value.ToDetail(await VersionWriter.ReadyVideosAsync(media, draft.Value, ct));
    }

    private static bool IsUniqueViolation(DbUpdateException e) =>
        e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
