namespace EnglishSchool.SharedKernel.Domain;

/// <summary>Base type for entities. Identity is a UUID v7 assigned by the application.</summary>
public abstract class Entity
{
    protected Entity(Guid id) => Id = id;

    /// <summary>For EF Core materialisation only.</summary>
    protected Entity()
    {
    }

    public Guid Id { get; protected init; }

    /// <summary>Creates a new time-ordered UUID v7.</summary>
    protected static Guid NewId() => Guid.CreateVersion7();
}
