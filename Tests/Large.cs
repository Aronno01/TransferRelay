using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using TransferRelay.Core;
using TransferRelay.Server;

// Full HTTP test using a reusable zero buffer and a nonzero tail.
static class Large
{
    public static async Task Run()
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException("Uses Linux sparse storage.");
        const int chunks = 12801;
        byte[] zeros = new byte[Store.Chunk],
            tail = "TransferRelay-large-file"u8.ToArray();
        var length = (long)chunks * zeros.Length + tail.Length;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        for (int i = 0; i < chunks; i++)
            hash.AppendData(zeros);
        hash.AppendData(tail);
        var source = new Source(
            "large.bin",
            length,
            Convert.ToHexStringLower(hash.GetHashAndReset())
        );
        Console.WriteLine($"Source {length} {source.Hash}");
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            using var db = new Store(folder.FullName);
            await using var receiver = new Receiver(db, Receiver.Addresses().First(), 18789);
            await receiver.Start();
            var url = new Uri(receiver.Link);
            using var client = new HttpClient(new HttpClientHandler { UseProxy = false })
            {
                BaseAddress = new Uri(url.GetLeftPart(UriPartial.Authority)),
                Timeout = TimeSpan.FromMinutes(20),
            };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                url.Fragment[1..]
            );
            async Task<Status> Post(string path, HttpContent content)
            {
                using var reply = await client.PostAsync(path, content);
                if (!reply.IsSuccessStatusCode)
                    throw new IOException(await reply.Content.ReadAsStringAsync());
                return await reply.Content.ReadFromJsonAsync<Status>();
            }
            var sw = Stopwatch.StartNew();
            var state = await Post("/start", JsonContentFor(source));
            var digest = Convert.ToHexStringLower(SHA256.HashData(zeros));
            for (int i = 0; i <= chunks; i++)
            {
                byte[] data = i == chunks ? tail : zeros;
                using var body = new ByteArrayContent(data);
                body.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                body.Headers.Add(
                    "Digest256",
                    i == chunks ? Convert.ToHexStringLower(SHA256.HashData(data)) : digest
                );
                var before = state.Offset;
                state = await Post($"/put?id={state.Id}&at={before}", body);
                if (state.Offset != before + data.Length)
                    throw new IOException("Bad acknowledgement");
                if (i % 1024 == 0 || i >= chunks - 1)
                    Console.WriteLine($"Committed {state.Offset} after {sw.Elapsed}");
            }
            state = await Post("/finish?id=" + state.Id, null);
            string path = Path.Combine(folder.FullName, state.Saved);
            if (state.State != "Completed" || new FileInfo(path).Length != length)
                throw new IOException("Incomplete");
            using var f = File.OpenRead(path);
            f.Position = length - tail.Length;
            var end = new byte[tail.Length];
            f.ReadExactly(end);
            if (!end.SequenceEqual(tail))
                throw new IOException("Tail differs");
            Console.WriteLine(
                $"Verified {length} bytes after {sw.Elapsed} SHA-256 {state.File.Hash}"
            );
        }
        finally
        {
            folder.Delete(true);
        }
    }

    static HttpContent JsonContentFor(Source source) =>
        new StringContent(
            System.Text.Json.JsonSerializer.Serialize(source),
            System.Text.Encoding.UTF8,
            "application/json"
        );
}
