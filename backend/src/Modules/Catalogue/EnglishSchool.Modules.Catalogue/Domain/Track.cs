using EnglishSchool.SharedKernel.Domain;

namespace EnglishSchool.Modules.Catalogue.Domain;

/// <summary>
/// A group of courses for one audience (Kids, Teens, Adults). Data, not an enum, so new tracks such as Business
/// English need no code change. <see cref="Code"/> is stable; the front end translates it for display.
/// </summary>
public sealed class Track : Entity
{
    public Track(Guid id, string code, int sortOrder)
        : base(id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        Code = code;
        SortOrder = sortOrder;
    }

    private Track()
    {
    }

    public string Code { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }
}
