namespace EnglishSchool.SharedKernel.Persistence;

/// <summary>
/// The signed-in caller's account. Module DbContexts use it in global query filters, so account data is scoped to
/// the caller by default. When there is no account (anonymous, staff, background jobs), filtered queries return
/// nothing: the filter fails closed, and code that must see across accounts says so with <c>IgnoreQueryFilters()</c>.
/// </summary>
public interface ICurrentAccount
{
    Guid? UserId { get; }

    Guid? AccountId { get; }
}
