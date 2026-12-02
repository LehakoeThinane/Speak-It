using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace EnglishSchool.Api.Infrastructure;

internal static class ForwardedHeadersSetup
{
    /// <summary>
    /// Trust <c>X-Forwarded-For</c>/<c>-Proto</c> only from proxies listed in configuration
    /// (<c>ForwardedHeaders:KnownProxies</c> and <c>ForwardedHeaders:KnownNetworks</c>). Nothing is trusted by default,
    /// so a client cannot spoof its IP to dodge the rate limiter. Cloudflare and App Service ranges are set in Stage 1b.
    /// </summary>
    public static IServiceCollection AddHostForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("ForwardedHeaders");
        var proxies = section.GetSection("KnownProxies").Get<string[]>() ?? [];
        var networks = section.GetSection("KnownNetworks").Get<string[]>() ?? [];

        return services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            foreach (var proxy in proxies)
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }

            foreach (var network in networks)
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }
        });
    }
}
