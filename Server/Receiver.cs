using System.Net;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TransferRelay.Core;

namespace TransferRelay.Server;

public sealed class Receiver : IAsyncDisposable
{
    readonly WebApplication app;
    readonly CancellationTokenSource stop = new();
    readonly SemaphoreSlim gate = new(1);
    readonly Store db;
    readonly Share share;

    public Receiver(IEnumerable<string> files, string ip, int port)
        : this(ip, port)
    {
        try
        {
            share = new Share(files);
        }
        catch
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
            throw;
        }
    }

    readonly string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
        host;
    public string Link => "http://" + host + "/#" + token;

    public static bool Private(IPAddress ip) =>
        ip?.GetAddressBytes() is [10, _, _, _] or [192, 168, _, _] or [172, >= 16 and <= 31, _, _];

    public static IEnumerable<string> Addresses() =>
        NetworkInterface
            .GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up)
            .OrderByDescending(n => n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
            .ThenByDescending(n => n.GetIPProperties().GatewayAddresses.Count > 0)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Where(a => Private(a.Address))
            .Select(a => a.Address.ToString())
            .Distinct();

    public Receiver(Store store, string ip, int port)
        : this(ip, port)
    {
        db = store;
    }

    Receiver(string ip, int port)
    {
        Store.Check(
            Addresses().Contains(ip) && port is >= 1024 and <= 65535,
            "Select a connected private IPv4 address and port 1024–65535"
        );
        host = $"{ip}:{port}";
        var b = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { ContentRootPath = AppContext.BaseDirectory }
        );
        b.Logging.ClearProviders();
        b.WebHost.ConfigureKestrel(k =>
        {
            k.Listen(IPAddress.Parse(ip), port);
            k.AddServerHeader = false;
            k.Limits.MaxConcurrentConnections = 16;
            k.Limits.MaxRequestBodySize = Store.Chunk;
            k.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
        });
        app = b.Build();
        app.Run(Handle);
    }

    public Task Start() => app.StartAsync();

    public async ValueTask DisposeAsync()
    {
        stop.Cancel();
        try
        {
            await app.StopAsync();
        }
        finally
        {
            try
            {
                await app.DisposeAsync();
            }
            finally
            {
                db?.Dispose();
                share?.Dispose();
                gate.Dispose();
                stop.Dispose();
            }
        }
    }

    async Task Handle(HttpContext c)
    {
        var q = c.Request;
        var r = c.Response;
        r.Headers.CacheControl = "no-store";
        r.Headers["Referrer-Policy"] = "no-referrer";
        r.Headers["Content-Security-Policy"] =
            "default-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
        r.Headers["X-Content-Type-Options"] = "nosniff";
        try
        {
            Store.Check(
                !stop.IsCancellationRequested
                    && Private(c.Connection.RemoteIpAddress)
                    && q.Host.Value == host
                    && (!q.Headers.ContainsKey("Origin") || q.Headers.Origin == "http://" + host),
                "Network rejected",
                403
            );
            string path = q.Path.Value;
            if (
                q.Method == "GET"
                && path
                    is "/"
                        or "/DM.ttf"
                        or "/hash.js"
                        or "/send.js"
                        or "/style.css"
                        or "/logo.svg"
            )
            {
                string file = path == "/" ? "index.html" : path[1..];
                r.ContentType = Path.GetExtension(file) switch
                {
                    ".html" => "text/html; charset=utf-8",
                    ".css" => "text/css",
                    ".svg" => "image/svg+xml",
                    ".ttf" => "font/ttf",
                    _ => "text/javascript",
                };
                using var asset = typeof(Receiver).Assembly.GetManifestResourceStream(
                    "TransferRelay.Server.web." + file
                );
                await asset.CopyToAsync(r.Body, c.RequestAborted);
                return;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(
                stop.Token,
                c.RequestAborted
            );
            var ct = timeout.Token;
            if (
                share != null
                && q.Method is "GET" or "HEAD"
                && path.StartsWith("/download/", StringComparison.Ordinal)
            )
            {
                await share.Download(c, ct);
                return;
            }
            Store.Check(
                q.Method == "POST" && q.Headers.Authorization == "Bearer " + token,
                "Scan the current QR code",
                401
            );
            if (share != null)
            {
                Store.Check(path == "/pair", "This link only allows downloads", 403);
                await share.Pair(r, ct);
                return;
            }
            if (path == "/pair")
            {
                await r.WriteAsJsonAsync(
                    new { receiver = Environment.MachineName, chunk = Store.Chunk },
                    ct
                );
                return;
            }
            Store.Check(await gate.WaitAsync(0, ct), "Receiver busy", 429);
            try
            {
                ct.ThrowIfCancellationRequested();
                string id = q.Query["id"];
                object result;
                switch (path)
                {
                    case "/start":
                        Store.Check(q.ContentLength is > 0 and <= 4096 && q.HasJsonContentType());
                        result = db.Start(await q.ReadFromJsonAsync<Source>(ct));
                        break;
                    case "/put":
                        timeout.CancelAfter(TimeSpan.FromMinutes(3));
                        Store.Check(
                            long.TryParse(q.Query["at"], out long at)
                                && q.ContentType == "application/octet-stream"
                        );
                        result = await db.Put(
                            id,
                            at,
                            q.Headers["Digest256"],
                            q.ContentLength,
                            q.Body,
                            ct
                        );
                        break;
                    case "/finish":
                        result = await db.Finish(id, ct);
                        break;
                    default:
                        throw new Fault(404, "Unknown operation");
                }
                await r.WriteAsJsonAsync(result, ct);
            }
            finally
            {
                gate.Release();
            }
        }
        catch (Exception ex) when (!r.HasStarted)
        {
            var error = ex switch
            {
                Fault f => (f.Code, f.Message),
                OperationCanceledException => (408, "Retry transfer"),
                JsonException or BadHttpRequestException => (400, "Invalid data"),
                _ => (500, "Check the PC folder, drive space and permissions"),
            };
            r.StatusCode = error.Item1;
            await r.WriteAsync(error.Item2);
        }
    }
}
