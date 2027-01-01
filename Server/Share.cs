using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using Microsoft.Win32.SafeHandles;
using TransferRelay.Core;

namespace TransferRelay.Server;

// Keep the selected Windows files open read-only until Stop. Never reopen a
// client-supplied path or serve a replacement file under an old range validator.
sealed class Share : IDisposable
{
    record Item(string Name, SafeFileHandle Handle, long Size);

    readonly Dictionary<string, Item> items = new();
    readonly string cookie = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    const string Prefix = "/download/";
    const string Key = "RelayDownload";
    readonly SemaphoreSlim slots = new(4);

    public Share(IEnumerable<string> paths)
    {
        try
        {
            foreach (var path in paths.Distinct(StringComparer.Ordinal))
            {
                Store.Check(
                    Path.IsPathFullyQualified(path)
                        && !path.StartsWith(@"\\")
                        && !path[Path.GetPathRoot(path).Length..].Contains(':')
                        && (
                            File.GetAttributes(path)
                            & (
                                FileAttributes.Directory
                                | FileAttributes.ReparsePoint
                                | FileAttributes.Device
                            )
                        ) == 0,
                    "Choose regular local files without links."
                );
                for (var parent = Directory.GetParent(path); parent != null; parent = parent.Parent)
                    Store.Check(
                        !parent.Attributes.HasFlag(FileAttributes.ReparsePoint),
                        "Choose files in a local folder without links."
                    );
                var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
                var handle = File.OpenHandle(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    FileOptions.Asynchronous
                );
                try
                {
                    items.Add(
                        Prefix + id,
                        new(Path.GetFileName(path), handle, RandomAccess.GetLength(handle))
                    );
                }
                catch
                {
                    handle.Dispose();
                    throw;
                }
            }
            Store.Check(items.Count > 0, "Choose files to share first.");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public Task Pair(HttpResponse response, CancellationToken ct)
    {
        response.Cookies.Append(
            Key,
            cookie,
            new CookieOptions
            {
                HttpOnly = true,
                SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict,
                Path = Prefix,
            }
        );
        return response.WriteAsJsonAsync(
            new
            {
                receiver = Environment.MachineName,
                downloads = items.Select(p => new
                {
                    url = p.Key,
                    name = p.Value.Name,
                    size = p.Value.Size,
                }),
            },
            ct
        );
    }

    public async Task Download(HttpContext context, CancellationToken ct)
    {
        var request = context.Request;
        context.Response.Headers["Cross-Origin-Resource-Policy"] = "same-origin";
        Store.Check(request.Cookies[Key] == cookie, "Scan the current QR code", 401);
        Store.Check(items.TryGetValue(request.Path.Value, out var file), "File unavailable", 404);
        Store.Check(await slots.WaitAsync(0, ct), "Finish a download and try again.", 429);
        try
        {
            using var cancel = ct.Register(context.Abort);
            var tag = new EntityTagHeaderValue("\"" + request.Path.Value[Prefix.Length..] + "\"");
            await Results
                .File(
                    new Reader(file),
                    "application/octet-stream",
                    file.Name,
                    enableRangeProcessing: true,
                    entityTag: tag
                )
                .ExecuteAsync(context);
        }
        finally
        {
            slots.Release();
        }
    }

    // Each HTTP range request owns its cursor. Disposing a response must
    // leave the session's handle usable by subsequent downloads.
    sealed class Reader(Item file) : Stream
    {
        public override long Length => file.Size;
        public override long Position { get; set; }
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;

        public override long Seek(long offset, SeekOrigin origin) =>
            Position = checked(
                offset
                + (
                    origin switch
                    {
                        SeekOrigin.Begin => 0,
                        SeekOrigin.Current => Position,
                        SeekOrigin.End => Length,
                        _ => throw new ArgumentException(nameof(origin)),
                    }
                )
            );

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken token = default
        )
        {
            int n = await RandomAccess.ReadAsync(file.Handle, buffer, Position, token);
            Position += n;
            return n;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int n = RandomAccess.Read(file.Handle, buffer.AsSpan(offset, count), Position);
            Position += n;
            return n;
        }

        public override void Flush() { }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();
    }

    public void Dispose()
    {
        foreach (var item in items.Values)
            item.Handle.Dispose();
        slots.Dispose();
    }
}
