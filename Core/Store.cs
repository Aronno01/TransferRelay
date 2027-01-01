using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TransferRelay.Core;

public record Source(string Name, long Size, string Hash);

public record Status(string Id, Source File, long Offset, string State, string Saved = null);

public class Fault(int code, string message) : Exception(message)
{
    public int Code => code;
}

public sealed class Store : IDisposable
{
    public const int Chunk = 4194304;
    readonly FileStream lease;

    public void Dispose() => lease?.Dispose();

    readonly string root,
        dir;
    readonly DriveInfo drive;
    readonly int records;
    readonly Dictionary<string, DateTime> receipts = new();
    readonly Dictionary<string, Status> items = new();
    public int Skipped { get; private set; }
    public Action<Status> Changed = _ => { };
    public IEnumerable<Status> Items => items.Values;

    public static void Check(bool ok, string message = "Invalid request", int code = 400)
    {
        if (!ok)
            throw new Fault(code, message);
    }

    static void Safe(string path)
    {
        for (var d = new DirectoryInfo(path); d != null; d = d.Parent)
            Check(
                !d.Attributes.HasFlag(FileAttributes.ReparsePoint),
                "Choose a folder without links",
                409
            );
    }

    // Allow joiners used in Indic text and emoji, keeping bidi and other format controls blocked.
    static bool Valid(string n, int maxLength = 220) =>
        !string.IsNullOrWhiteSpace(n)
        && n.Length <= maxLength
        && !Regex.IsMatch(
            n,
            @"[\p{Cf}-[\u200C\u200D]]|[\p{Cc}<>:""/\\|?*]|[ .]$|^(con|prn|aux|nul|clock\$|conin\$|conout\$|com[0-9¹²³]|lpt[0-9¹²³]) *(\.|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        )
        && !n.StartsWith(".transferrelay", StringComparison.OrdinalIgnoreCase);

    static string Key(Source f) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(f)));

    void Validate(Source f) =>
        Check(
            f != null
                && Valid(f.Name)
                && f.Size >= 0
                && Regex.IsMatch(f.Hash ?? "", @"\A[a-f0-9]{64}\z"),
            "Check filename, size or digest"
        );

    string PathFor(string id, string suffix)
    {
        Safe(dir);
        var p = Path.Combine(dir, id + suffix);
        Check(new FileInfo(p).LinkTarget == null, "Unsafe storage link", 409);
        if (File.Exists(p))
            Safe(p);
        return p;
    }

    public Store(string folder, int capacity = 100)
    {
        records = Math.Clamp(capacity, 1, 100);
        root = Path.GetFullPath(folder);
        Safe(root);
        drive = new DriveInfo(Path.GetPathRoot(root));
        dir = Path.Combine(root, ".transferrelay-partials");
        Directory.CreateDirectory(dir);
        Safe(dir);
        lease = new FileStream(
            PathFor("folder", ".lock"),
            FileMode.OpenOrCreate,
            FileAccess.ReadWrite,
            FileShare.None
        );
        try
        {
            foreach (var p in Directory.EnumerateFiles(dir, "*.json").Take(1000))
            {
                try
                {
                    string id = Path.GetFileNameWithoutExtension(p);
                    Check(
                        Regex.IsMatch(id, @"\A[A-F0-9]{64}\z")
                            && new FileInfo(PathFor(id, ".json")).Length < 8192
                    );
                    var s = JsonSerializer.Deserialize<Status>(File.ReadAllBytes(p));
                    Validate(s?.File);
                    Check(
                        s.Id == id && Key(s.File) == id && (s.Saved == null || Valid(s.Saved, 255))
                    );
                    Check(
                        s.Offset >= 0
                            && s.Offset <= s.File.Size
                            && (s.Offset == s.File.Size || s.Offset % Chunk == 0)
                    );
                    var part = PathFor(id, ".part");
                    if (File.Exists(part))
                    {
                        long len = Math.Min(new FileInfo(part).Length, s.Offset);
                        if (len != s.File.Size)
                            len -= len % Chunk;
                        using var stream = File.OpenWrite(part);
                        stream.SetLength(len);
                        s = s with
                        {
                            Offset = len,
                            State =
                                s.State == "Checksum failed" ? "Checksum failed" : "Interrupted",
                            Saved = null,
                        };
                    }
                    else if (s.Saved == null || Absent(Path.Combine(root, s.Saved)))
                    {
                        s = s with { State = "Missing file" };
                    }
                    else
                    {
                        Check(s.Offset == s.File.Size);
                        Safe(Path.Combine(root, s.Saved));
                        s = s with
                        {
                            State =
                                s.State == "Completed"
                                && new FileInfo(Path.Combine(root, s.Saved)).Length == s.File.Size
                                    ? "Completed"
                                    : "Check file",
                        };
                    }
                    if (items.Count < records)
                    {
                        if (s.State == "Completed")
                            receipts[id] = File.GetLastWriteTimeUtc(p);
                        items.TryAdd(id, s);
                    }
                    else
                        Skipped++;
                }
                catch (Exception e)
                    when (e is JsonException or Fault or IOException or UnauthorizedAccessException)
                {
                    Skipped++;
                }
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    Status Save(Status s)
    {
        var tmp = PathFor(s.Id, Guid.NewGuid() + ".tmp");
        using (var w = new FileStream(tmp, FileMode.CreateNew))
        {
            JsonSerializer.Serialize(w, s);
            w.Flush(true);
        }
        File.Move(tmp, PathFor(s.Id, ".json"), true);
        if (s.State == "Completed")
            receipts[s.Id] = DateTime.UtcNow;
        items[s.Id] = s;
        Changed(s);
        return s;
    }

    void Space(long need) =>
        Check(
            need <= drive.AvailableFreeSpace - 1048576,
            "Free up space on the receiving drive, then retry.",
            507
        );

    void CheckStorage(long length, long offset)
    {
        if (drive.DriveFormat.Equals("FAT32", StringComparison.OrdinalIgnoreCase))
            Check(
                length <= uint.MaxValue,
                "FAT32 cannot store this file. Choose an NTFS or exFAT folder.",
                507
            );
        // Linux can represent zero-filled extents as holes. Recheck space for each write.
        var remaining = length - offset;
        Space(OperatingSystem.IsLinux() ? Math.Min(remaining, Chunk) : remaining);
    }

    public Status Get(string id) =>
        items.TryGetValue(id ?? "", out var s)
            ? s
            : throw new Fault(404, "Select the original again");

    // Never interpret access errors or an unavailable drive as a removed file.
    static bool Absent(string path)
    {
        try
        {
            File.GetAttributes(path);
            return false;
        }
        catch (FileNotFoundException)
        {
            return true;
        }
    }

    bool MissingReceipt(Status s) =>
        s.Saved != null
        && (s.State is "Completed" or "Check file")
        && Absent(Path.Combine(root, s.Saved));

    Status Begin(string id, Source f)
    {
        var part = PathFor(id, ".part");
        if (!Absent(part))
        {
            // Without a manifest no offset is trustworthy. Keep the original bytes
            // out of the active namespace and never overwrite an earlier orphan.
            File.Move(part, PathFor(id, "." + Guid.NewGuid().ToString("N") + ".orphan"));
        }
        File.Open(part, FileMode.CreateNew).Dispose();
        var ready = Save(new(id, f, 0, "Ready"));
        receipts.Remove(id);
        return ready;
    }

    public Status Start(Source f)
    {
        Validate(f);
        string id = Key(f);
        if (items.TryGetValue(id, out var s))
        {
            if (s.State == "Missing file" || MissingReceipt(s))
            {
                CheckStorage(f.Size, 0);
                return Begin(id, f);
            }
            Check(
                s.State != "Checksum failed",
                "On the PC, stop receiving and discard the damaged partial. Then retry.",
                422
            );
            if (s.Offset < f.Size)
                CheckStorage(f.Size, s.Offset);
            return s;
        }
        CheckStorage(f.Size, 0);
        Check(
            Absent(PathFor(id, ".json")),
            "Recovery data needs attention. Choose another folder on the PC.",
            409
        );
        // Retire only a receipt. Never delete a partial or the delivered file.
        if (items.Count >= records)
        {
            var oldest = items.Values.FirstOrDefault(x =>
                x.State == "Missing file" && x.Saved != null
            ) ?? items.Values.Where(x => x.State == "Completed").MinBy(x => receipts[x.Id]);
            if (oldest != null)
            {
                Check(Absent(PathFor(oldest.Id, ".part")), "Check recovery data on the PC", 409);
                File.Delete(PathFor(oldest.Id, ".json"));
                items.Remove(oldest.Id);
                receipts.Remove(oldest.Id);
                Changed(oldest with { State = "Removed" });
            }
        }
        Check(items.Count < records, "Finish or discard a partial on the PC to make room", 409);
        return Begin(id, f);
    }

    public async Task<Status> Put(
        string id,
        long at,
        string hash,
        long? length,
        Stream input,
        CancellationToken ct
    )
    {
        var s = Get(id);
        Check(
            at >= 0 && at <= s.Offset && at % Chunk == 0 && at < s.File.Size,
            "Refresh transfer offset",
            409
        );
        int count = (int)Math.Min(Chunk, s.File.Size - at);
        Check(count == length);
        var bytes = System.Buffers.ArrayPool<byte>.Shared.Rent(count);
        try
        {
            await input.ReadExactlyAsync(bytes.AsMemory(0, count), ct);
            Check(
                Convert.ToHexStringLower(SHA256.HashData(bytes.AsSpan(0, count))) == hash,
                "Chunk checksum failed",
                422
            );
            if (at < s.Offset)
                return s;
            Space(count);
            using var w = new FileStream(
                PathFor(id, ".part"),
                FileMode.Open,
                FileAccess.Write,
                FileShare.None,
                65536,
                true
            );
            Check(w.Length >= at, "Restart receiving to recover", 409);
            w.SetLength(at);
            if (OperatingSystem.IsLinux() && !bytes.AsSpan(0, count).ContainsAnyExcept((byte)0))
            {
                ct.ThrowIfCancellationRequested();
                w.SetLength(at + count);
            }
            else
            {
                w.Position = at;
                await w.WriteAsync(bytes.AsMemory(0, count), ct);
            }
            w.Flush(true);
            return Save(s with { Offset = at + count, State = "Receiving" });
        }
        finally
        {
            System.Buffers.ArrayPool<byte>.Shared.Return(bytes, true);
        }
    }

    public async Task<Status> Finish(string id, CancellationToken ct)
    {
        var s = Get(id);
        Check(s.Offset == s.File.Size, "Incomplete", 409);
        Check(
            s.State != "Checksum failed",
            "Discard the damaged partial on the PC before retrying.",
            422
        );
        try
        {
            Changed(s with { State = "Verifying" });
            var part = PathFor(id, ".part");
            bool moved = !File.Exists(part);
            Check(!moved || s.Saved != null);
            string path = moved ? Path.Combine(root, s.Saved) : part;
            Safe(path);
            using (var r = File.OpenRead(path))
            {
                if (
                    r.Length != s.File.Size
                    || Convert.ToHexStringLower(await SHA256.HashDataAsync(r, ct)) != s.File.Hash
                )
                {
                    if (!moved)
                        Save(s with { State = "Checksum failed" });
                    throw new Fault(
                        422,
                        moved
                            ? "Saved file changed. Clear its record on the PC and retry."
                            : "Checksum failed. Stop receiving and discard the damaged partial on the PC, then retry."
                    );
                }
            }
            if (!moved)
            {
                var name = s.File.Name;
                for (int i = 0; ; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    // Bound sequential probes in crowded directories, not the number of copies.
                    var suffix =
                        i < 100
                            ? i.ToString(System.Globalization.CultureInfo.InvariantCulture)
                            : RandomNumberGenerator.GetHexString(12);
                    var target =
                        i == 0
                            ? name
                            : $"{Path.GetFileNameWithoutExtension(name)} ({suffix}){Path.GetExtension(name)}";
                    path = Path.Combine(root, target);
                    if (File.Exists(path) || Directory.Exists(path))
                        continue;
                    ct.ThrowIfCancellationRequested();
                    s = Save(s with { Saved = target });
                    try
                    {
                        File.Move(part, path);
                        break;
                    }
                    catch (IOException) when (File.Exists(path)) { }
                }
            }
            Check(File.Exists(path), "Check receiving folder", 409);
            return Save(s with { State = "Completed" });
        }
        catch (Exception) when (MissingReceipt(s))
        {
            // The user may have moved a previously delivered file between Start and Finish.
            receipts.Remove(id);
            items[id] = s with { State = "Missing file" };
            Changed(items[id]);
            throw new Fault(409, "Saved file moved. Retry to send a new copy.");
        }
        catch (Fault ex) when (ex.Code == 422)
        {
            if (Get(id).State != "Checksum failed")
                Changed(s with { State = "Saved file changed" });
            throw;
        }
        catch
        {
            Changed(s with { State = "Verification interrupted" });
            throw;
        }
    }

    public void Forget(string id)
    {
        var s = Get(id);
        File.Delete(PathFor(id, ".part"));
        File.Delete(PathFor(id, ".json"));
        items.Remove(id);
        receipts.Remove(id);
        Changed(s with { State = "Removed" });
    }
}
