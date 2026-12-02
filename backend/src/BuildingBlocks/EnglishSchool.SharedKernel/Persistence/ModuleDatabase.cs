using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EnglishSchool.SharedKernel.Persistence;

/// <summary>A module's database schema, so the Host can apply migrations at startup in Development and tests.</summary>
public interface IModuleDatabase
{
    string Name { get; }

    Task MigrateAsync(CancellationToken cancellationToken);
}

internal sealed class ModuleDatabase<TContext>(IServiceScopeFactory scopeFactory) : IModuleDatabase
    where TContext : DbContext
{
    public string Name => typeof(TContext).Name;

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TContext>().Database.MigrateAsync(cancellationToken);
    }
}

public static class ModuleDatabaseExtensions
{
    public static IServiceCollection AddModuleDatabase<TContext>(this IServiceCollection services)
        where TContext : DbContext =>
        services.AddSingleton<IModuleDatabase, ModuleDatabase<TContext>>();
}
