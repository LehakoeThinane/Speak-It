namespace EnglishSchool.IntegrationTests.Infrastructure;

/// <summary>A clock tests can move. Avoids a dependency for something this small.</summary>
public sealed class MutableTimeProvider(DateTimeOffset start) : TimeProvider
{
    private DateTimeOffset _now = start;

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
