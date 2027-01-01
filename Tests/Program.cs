using System.Diagnostics;
using System.Security.Cryptography;
using TransferRelay.Core;

if (args.FirstOrDefault() == "--large")
{
    await Large.Run();
    return;
}
if (args.FirstOrDefault() == "--share")
{
    await Host.Share(args[1..]);
    return;
}
if (args.Length > 0)
{
    await Host.Run(args[0]);
    return;
}
var folder = Directory.CreateTempSubdirectory().FullName;
var watch = Stopwatch.StartNew();
Store db = new(folder);
static string H(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));
static void Assert(bool ok)
{
    if (!ok)
        throw new Exception("Assertion failed");
}
static async Task Reject(Func<Task> a)
{
    try
    {
        await a();
    }
    catch (Fault)
    {
        return;
    }
    throw new Exception("Accepted");
}
Assert(H([]) == "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855");
foreach (var name in new[] { "../evil", "NUL.mp4", "a:b", "COM1", "x." })
    await Reject(() => Task.FromResult(db.Start(new(name, 0, H([])))));
foreach (int size in new[] { 0, 7, Store.Chunk, Store.Chunk * 2 + 17, Store.Chunk * 32 + 13 })
{
    var bytes = RandomNumberGenerator.GetBytes(size);
    Source f = new("বাংলা video.mp4", size, H(bytes));
    var id = db.Start(f).Id;
    for (int i = 0; i < size; i += Store.Chunk)
    {
        var b = bytes[i..Math.Min(size, i + Store.Chunk)];
        Task<Status> Put(int offset, string h) =>
            db.Put(id, offset, h, b.Length, new MemoryStream(b), default);
        await Reject(() => Put(i + 1, H(b)));
        await Reject(() => Put(i, "bad"));
        await Put(i, H(b));
        if (i == 0)
        {
            using (
                var w = File.Open(
                    Path.Combine(folder, ".transferrelay-partials", id + ".part"),
                    FileMode.Append
                )
            )
                w.WriteByte(1);
            db.Dispose();
            db = new(folder);
            Assert(db.Start(f).Offset == b.Length);
            Assert((await Put(i, H(b))).Offset == b.Length);
        }
    }
    var done = await db.Finish(id, default);
    Assert(File.ReadAllBytes(Path.Combine(folder, done.Saved)).SequenceEqual(bytes));
    Console.WriteLine($"{size} bytes verified, {watch.ElapsedMilliseconds} ms cumulative");
}
var wrong = db.Start(new("bad", 1, H([2])));
await db.Put(wrong.Id, 0, H([1]), 1, new MemoryStream([1]), default);
await Reject(() => db.Finish(wrong.Id, default));
Assert(db.Start(new("bad", 1, H([1]))).Id != wrong.Id);
db.Forget(wrong.Id);
db.Dispose();
Directory.Delete(folder, true);

var regression = Directory.CreateTempSubdirectory();
try
{
    using (var store = new Store(regression.FullName))
    {
        var empty = new Source("empty", 0, H([]));
        var first = store.Start(empty);
        await store.Finish(first.Id, default);
        var broken = store.Start(new("broken", 1, H([2])));
        await store.Put(broken.Id, 0, H([1]), 1, new MemoryStream([1]), default);
        string state = null;
        store.Changed = s => state = s.State;
        await Reject(() => store.Finish(broken.Id, default));
        Assert(state == "Checksum failed");
        await Reject(() => Task.FromResult(store.Start(broken.File)));
        for (int i = 1; i <= 102; i++)
        {
            var row = store.Start(empty with { Name = i + ".bin" });
            await store.Finish(row.Id, default);
        }
        Assert(
            store.Items.Count() == 100 && File.Exists(Path.Combine(regression.FullName, "empty"))
        );
    }
    File.WriteAllText(
        Path.Combine(regression.FullName, ".transferrelay-partials", new string('F', 64) + ".json"),
        "{"
    );
    using var recovered = new Store(regression.FullName);
    Assert(recovered.Skipped == 1 && recovered.Items.Count(x => x.State == "Completed") == 99);
    var damaged = recovered.Items.Single(x => x.State == "Checksum failed");
    recovered.Forget(damaged.Id);
    Assert(recovered.Start(damaged.File).Offset == 0);
    Console.WriteLine("Receipt rollover, corrupt record isolation and checksum recovery passed");
}
finally
{
    regression.Delete(true);
}

var crowded = Directory.CreateTempSubdirectory();
try
{
    var stem = new string('a', 216);
    string original = stem + ".txt";
    File.WriteAllText(Path.Combine(crowded.FullName, original), "keep");
    for (int i = 1; i < 100; i++)
        File.WriteAllText(Path.Combine(crowded.FullName, $"{stem} ({i}).txt"), "keep");
    string saved;
    using (var store = new Store(crowded.FullName))
    {
        var entry = store.Start(new(original, 1, H([3])));
        await store.Put(entry.Id, 0, H([3]), 1, new MemoryStream([3]), default);
        saved = (await store.Finish(entry.Id, default)).Saved;
    }
    using var reopened = new Store(crowded.FullName);
    Assert(reopened.Skipped == 0 && reopened.Items.Single().Saved == saved);
    Assert(File.ReadAllText(Path.Combine(crowded.FullName, original)) == "keep");
    Assert(
        File.ReadAllBytes(Path.Combine(crowded.FullName, saved)).SequenceEqual(new byte[] { 3 })
    );
    Console.WriteLine("Crowded filename fallback and long receipt passed");
}
finally
{
    crowded.Delete(true);
}
await Recovery.Run();
