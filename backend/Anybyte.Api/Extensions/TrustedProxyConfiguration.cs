using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace Anybyte.Extensions;

public static class TrustedProxyConfiguration
{
    public static void Apply(ForwardedHeadersOptions options, IConfiguration configuration)
    {
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        options.ForwardLimit = 1;
        options.RequireHeaderSymmetry = true;
        options.ForwardedHeaders = ForwardedHeaders.None;
        foreach (var entry in configuration.GetSection("ReverseProxy:KnownProxies").GetChildren())
        {
            if (string.IsNullOrWhiteSpace(entry.Value)) continue;
            if (!IPAddress.TryParse(entry.Value, out var address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
                throw new InvalidOperationException("ReverseProxy:KnownProxies must contain explicit proxy IP addresses.");
            options.KnownProxies.Add(address);
        }
        // Without a configured proxy, ignore all forwarded headers, including on local requests.
        if (options.KnownProxies.Count > 0)
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    }
}
