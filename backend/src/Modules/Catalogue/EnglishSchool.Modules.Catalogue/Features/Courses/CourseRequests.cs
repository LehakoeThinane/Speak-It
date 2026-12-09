using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.Modules.Catalogue.Features.Shared;
using EnglishSchool.Modules.Catalogue.Features.Versions;
using FluentValidation;

namespace EnglishSchool.Modules.Catalogue.Features.Courses;

public sealed record TrackDto(Guid Id, string Code);

/// <summary>A row in the admin course list: the version being worked on and the newest published one.</summary>
public sealed record CourseListItem(
    Guid Id,
    Guid TrackId,
    string Level,
    string Slug,
    string Title,
    DateTimeOffset UpdatedAt,
    CourseVersionSummary? OpenVersion,
    CourseVersionSummary? LiveVersion);

/// <summary>A new course. <see cref="Level"/> is A1–C2; the slug can't change later.</summary>
public sealed record CreateCourseRequest(Guid TrackId, string Level, string Slug, string Title, string? Summary);

/// <summary>Created course and the ID of its first, empty draft version.</summary>
public sealed record CreateCourseResponse(CourseDetail Course, Guid DraftVersionId);

public sealed record UpdateCourseRequest(Guid TrackId, string Level, string Title, string? Summary);

public sealed record MarkdownPreviewRequest(string Markdown);

public sealed record MarkdownPreviewResponse(string Html);

internal sealed class CreateCourseRequestValidator : AbstractValidator<CreateCourseRequest>
{
    public CreateCourseRequestValidator()
    {
        RuleFor(r => r.Slug).Must(Course.IsValidSlug).WithErrorCode("catalogue.slug_invalid");
        RuleFor(r => r.Level).Must(ItemFieldsExtensions.IsEnumName<CefrLevel>).WithErrorCode("catalogue.level_invalid");
        RuleFor(r => r.Title).NotEmpty().WithErrorCode("catalogue.title_required")
            .MaximumLength(Course.TitleMaxLength).WithErrorCode("catalogue.title_too_long");
        RuleFor(r => r.Summary).MaximumLength(Course.SummaryMaxLength).WithErrorCode("catalogue.summary_too_long");
    }
}

internal sealed class UpdateCourseRequestValidator : AbstractValidator<UpdateCourseRequest>
{
    public UpdateCourseRequestValidator()
    {
        RuleFor(r => r.Level).Must(ItemFieldsExtensions.IsEnumName<CefrLevel>).WithErrorCode("catalogue.level_invalid");
        RuleFor(r => r.Title).NotEmpty().WithErrorCode("catalogue.title_required")
            .MaximumLength(Course.TitleMaxLength).WithErrorCode("catalogue.title_too_long");
        RuleFor(r => r.Summary).MaximumLength(Course.SummaryMaxLength).WithErrorCode("catalogue.summary_too_long");
    }
}

internal sealed class MarkdownPreviewRequestValidator : AbstractValidator<MarkdownPreviewRequest>
{
    public MarkdownPreviewRequestValidator() =>
        RuleFor(r => r.Markdown).NotNull().MaximumLength(LessonItem.BodyMaxLength).WithErrorCode("catalogue.body_too_long");
}
