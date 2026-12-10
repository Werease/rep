using Anybyte.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Net;

namespace Anybyte.GitHub.Tests;

public static class TrustedProxyChecks
{
    public static async Task RunAsync(Action<bool, string> check)
    {
        static ForwardedHeadersOptions Options(string? proxy)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                { ["ReverseProxy:KnownProxies:0"] = proxy }).Build();
            var options = new ForwardedHeadersOptions();
            TrustedProxyConfiguration.Apply(options, configuration);
            return options;
        }
        static async Task<HttpContext> Request(ForwardedHeadersOptions options, string peer, string proto = "https", string forwardedFor = "203.0.113.7")
        {
            var context = new DefaultHttpContext();
            context.Request.Scheme = "http";
            context.Connection.RemoteIpAddress = IPAddress.Parse(peer);
            context.Request.Headers["X-Forwarded-Proto"] = proto;
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
            context.Request.Headers["X-Forwarded-Host"] = "untrusted.example";
            context.Request.Host = new HostString("any-byte.ru");
            await new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance,
                Microsoft.Extensions.Options.Options.Create(options)).Invoke(context);
            return context;
        }
        var trusted = await Request(Options("172.18.0.1"), "172.18.0.1");
        check(trusted.Request.IsHttps && trusted.Connection.RemoteIpAddress!.ToString() == "203.0.113.7" && trusted.Request.Host.Value == "any-byte.ru",
            "Trusted proxy restores HTTPS and client IP without accepting forwarded host");
        var spoofed = await Request(Options("172.18.0.1"), "203.0.113.9");
        check(!spoofed.Request.IsHttps && spoofed.Connection.RemoteIpAddress!.ToString() == "203.0.113.9", "Untrusted clients cannot spoof HTTPS or rate-limit IP through headers");
        check(!(await Request(Options(null), "127.0.0.1")).Request.IsHttps, "Without explicit proxy configuration forwarded headers are ignored");
        check(!(await Request(Options("172.18.0.1"), "172.18.0.1", "https", "203.0.113.1, 203.0.113.2")).Request.IsHttps,
            "Mismatched forwarded header chains are rejected");
        var chain = await Request(Options("172.18.0.1"), "172.18.0.1", "https, http", "203.0.113.1, 203.0.113.2");
        check(!chain.Request.IsHttps && chain.Connection.RemoteIpAddress!.ToString() == "203.0.113.2", "Only the immediate proxy hop is consumed");
        foreach (var invalid in new[] { "0.0.0.0", "::", "invalid-address" })
        {
            var rejected = false;
            try { Options(invalid); } catch (InvalidOperationException) { rejected = true; }
            check(rejected, "Proxy configuration rejects non-specific or invalid IP: " + invalid);
        }
    }
}
