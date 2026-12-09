using EnglishSchool.Modules.Catalogue.Domain;
using EnglishSchool.Modules.Catalogue.Features.Shared;
using FluentValidation;

namespace EnglishSchool.Modules.Catalogue.Features.Versions;

/// <summary>A module's title and suggested week (1–104).</summary>
public sealed record ModuleRequest(string Title, int Week);

/// <summary>The full new order: every current ID exactly once.</summary>
public sealed record OrderRequest(IReadOnlyList<Guid> Ids);

/// <summary>Moves an item to a module (its own or another) at a zero-based position.</summary>
public sealed record MoveItemRequest(Guid ToModuleId, int Index);

/// <summary>Why a version in review is sent back to draft.</summary>
public sealed record ReturnRequest(string Comment);

/// <summary>Fields shared by adding and updating an item.</summary>
public interface IItemFields
{
    string Title { get; }

    bool IsGraded { get; }

    bool IsFreePreview { get; }

    int EstimatedMinutes { get; }

    int? DueOffsetDays { get; }

    UnlockRuleDto UnlockRule { get; }

    Guid? MediaId { get; }

    string? BodyMarkdown { get; }
}

/// <summary>A new item. <see cref="Type"/> is Video, Reading, Download, Quiz, Assignment or Speaking.</summary>
public sealed record AddItemRequest(
    string Type,
    string Title,
    bool IsGraded,
    bool IsFreePreview,
    int EstimatedMinutes,
    int? DueOffsetDays,
    UnlockRuleDto UnlockRule,
    Guid? MediaId,
    string? BodyMarkdown) : IItemFields;

/// <summary>New values for an item. The type can't change.</summary>
public sealed record UpdateItemRequest(
    string Title,
    bool IsGraded,
    bool IsFreePreview,
    int EstimatedMinutes,
    int? DueOffsetDays,
    UnlockRuleDto UnlockRule,
    Guid? MediaId,
    string? BodyMarkdown) : IItemFields;

internal static class ItemFieldsExtensions
{
    /// <summary>Validated by the request validators, so parsing can't fail here.</summary>
    public static LessonItemDetails ToDetails(this IItemFields r) => new(
        r.Title,
        r.IsGraded,
        r.IsFreePreview,
        r.EstimatedMinutes,
        r.DueOffsetDays,
        UnlockRule.Create(Enum.Parse<UnlockKind>(r.UnlockRule.Kind), r.UnlockRule.Days).Value,
        r.MediaId,
        r.BodyMarkdown);

    public static bool IsEnumName<TEnum>(string? value)
        where TEnum : struct, Enum =>
        value is not null && Enum.GetNames<TEnum>().Contains(value, StringComparer.Ordinal);
}

internal sealed class ModuleRequestValidator : AbstractValidator<ModuleRequest>
{
    public ModuleRequestValidator()
    {
        RuleFor(r => r.Title).NotEmpty().WithErrorCode("catalogue.title_required")
            .MaximumLength(CourseModule.TitleMaxLength).WithErrorCode("catalogue.title_too_long");
        RuleFor(r => r.Week).InclusiveBetween(1, CourseModule.MaxWeek).WithErrorCode("catalogue.week_invalid");
    }
}

internal sealed class OrderRequestValidator : AbstractValidator<OrderRequest>
{
    public OrderRequestValidator() =>
        RuleFor(r => r.Ids).NotNull().WithErrorCode("catalogue.order_mismatch");
}

internal sealed class MoveItemRequestValidator : AbstractValidator<MoveItemRequest>
{
    public MoveItemRequestValidator() =>
        RuleFor(r => r.Index).GreaterThanOrEqualTo(0).WithErrorCode("catalogue.index_invalid");
}

internal sealed class ReturnRequestValidator : AbstractValidator<ReturnRequest>
{
    public ReturnRequestValidator() =>
        RuleFor(r => r.Comment).NotEmpty().WithErrorCode("catalogue.return_comment_required")
            .MaximumLength(CourseVersion.ReviewCommentMaxLength).WithErrorCode("catalogue.comment_too_long");
}

internal abstract class ItemFieldsValidator<T> : AbstractValidator<T>
    where T : IItemFields
{
    protected ItemFieldsValidator()
    {
        RuleFor(r => r.Title).NotEmpty().WithErrorCode("catalogue.title_required")
            .MaximumLength(LessonItem.TitleMaxLength).WithErrorCode("catalogue.title_too_long");
        RuleFor(r => r.EstimatedMinutes).InclusiveBetween(1, LessonItem.MaxEstimatedMinutes)
            .WithErrorCode("catalogue.minutes_invalid");
        RuleFor(r => r.DueOffsetDays).InclusiveBetween(0, LessonItem.MaxDueOffsetDays)
            .When(r => r.DueOffsetDays is not null).WithErrorCode("catalogue.due_offset_invalid");
        RuleFor(r => r.BodyMarkdown).MaximumLength(LessonItem.BodyMaxLength).WithErrorCode("catalogue.body_too_long");
        RuleFor(r => r.UnlockRule)
            .NotNull().WithErrorCode("catalogue.unlock_rule_invalid")
            .Must(rule => ItemFieldsExtensions.IsEnumName<UnlockKind>(rule.Kind)
                && UnlockRule.Create(Enum.Parse<UnlockKind>(rule.Kind), rule.Days).IsSuccess)
            .When(r => r.UnlockRule is not null)
            .WithErrorCode("catalogue.unlock_rule_invalid");
    }
}

internal sealed class AddItemRequestValidator : ItemFieldsValidator<AddItemRequest>
{
    public AddItemRequestValidator() =>
        RuleFor(r => r.Type).Must(ItemFieldsExtensions.IsEnumName<LessonItemType>).WithErrorCode("catalogue.item_type_invalid");
}

internal sealed class UpdateItemRequestValidator : ItemFieldsValidator<UpdateItemRequest>;
