using System.Security.Cryptography;
using TransferRelay.Core;

static class Recovery
{
    static readonly byte[] Data = [3, 1, 4, 1, 5];
    static readonly string Hash = Convert.ToHexStringLower(SHA256.HashData(Data));

    static Source FileSpec(string name) => new(name, Data.Length, Hash);

    static void Require(bool condition)
    {
        if (!condition)
            throw new Exception("Recovery assertion failed");
    }

    static async Task Deliver(Store store, Source source)
    {
        var entry = store.Start(source);
        Require(entry.Offset == 0 && entry.Saved == null);
        await store.Put(entry.Id, 0, Hash, Data.Length, new MemoryStream(Data), default);
        var result = await store.Finish(entry.Id, default);
        Require(result.State == "Completed" && result.Saved == source.Name);
    }

    static async Task MovedBatch(string root)
    {
        var organized = Directory.CreateDirectory(Path.Combine(root, "organized"));
        using (var db = new Store(root))
        {
            for (int i = 0; i < 100; i++)
            {
                var file = FileSpec($"{i}.bin");
                await Deliver(db, file);
                File.Move(
                    Path.Combine(root, file.Name),
                    Path.Combine(organized.FullName, file.Name)
                );
            }
        }
        using var reopened = new Store(root);
        await Deliver(reopened, FileSpec("next.bin"));
        await Deliver(reopened, FileSpec("99.bin"));
        Require(reopened.Items.Count() <= 100 && organized.GetFiles().Length == 100);
        Require(organized.GetFiles().All(f => File.ReadAllBytes(f.FullName).SequenceEqual(Data)));
    }

    static async Task MissingManifest(string root)
    {
        foreach (var length in new[] { 0, Data.Length })
        {
            var source = FileSpec($"orphan-{length}.bin");
            var work = Path.Combine(root, ".transferrelay-partials");
            string id;
            using (var db = new Store(root))
            {
                id = db.Start(source).Id;
                if (length > 0)
                    await db.Put(id, 0, Hash, length, new MemoryStream(Data), default);
            }
            File.Delete(Path.Combine(work, id + ".json"));
            using var reopened = new Store(root);
            await Deliver(reopened, source);
            Require(File.ReadAllBytes(Path.Combine(root, source.Name)).SequenceEqual(Data));
            if (length > 0)
                Require(
                    Directory
                        .GetFiles(work, id + "*.orphan")
                        .Any(p => File.ReadAllBytes(p).SequenceEqual(Data))
                );
        }
    }

    static async Task ProtectRecoveryData(string root)
    {
        var pending = FileSpec("pending.bin");
        var moved = FileSpec("organized.bin");
        string id;
        using (var db = new Store(root, 2))
        {
            id = db.Start(pending).Id;
            await db.Put(id, 0, Hash, Data.Length, new MemoryStream(Data), default);
            await Deliver(db, moved);
            File.Move(Path.Combine(root, moved.Name), Path.Combine(root, "elsewhere.bin"));
        }
        using (var reopened = new Store(root, 2))
        {
            await Deliver(reopened, FileSpec("new.bin"));
            Require(reopened.Start(pending).Offset == Data.Length);
        }
        var work = Path.Combine(root, ".transferrelay-partials");
        var manifest = Path.Combine(work, id + ".json");
        File.WriteAllText(manifest, "{");
        using var damaged = new Store(root);
        Require(damaged.Skipped == 1);
        try
        {
            damaged.Start(pending);
            throw new Exception("Unreadable manifest overwritten");
        }
        catch (Fault e) when (e.Code == 409) { }
        Require(File.ReadAllText(manifest) == "{");
        Require(File.ReadAllBytes(Path.Combine(work, id + ".part")).SequenceEqual(Data));
    }

    static async Task UnicodeNames(string root)
    {
        string[] names = ["র\u200D্যাব.txt", "ক্\u200Cষ.txt", "family-👩‍👩‍👧.jpg"];
        using (var db = new Store(root))
        {
            foreach (var name in names)
                await Deliver(db, FileSpec(name));
            foreach (
                var name in new[]
                {
                    "bad\u202Egnp.exe",
                    "bad\u200Bname",
                    "bad\u2066name",
                    "bad\tname",
                }
            )
            {
                try
                {
                    db.Start(FileSpec(name));
                    throw new Exception("Unsafe name accepted");
                }
                catch (Fault e) when (e.Code == 400) { }
            }
        }
        using var reopened = new Store(root);
        Require(reopened.Skipped == 0);
        foreach (var name in names)
        {
            Require(reopened.Start(FileSpec(name)).State == "Completed");
            Require(File.ReadAllBytes(Path.Combine(root, name)).SequenceEqual(Data));
        }
    }

    static async Task MovedLive(string root)
    {
        var source = FileSpec("live.bin");
        var path = Path.Combine(root, source.Name);
        using var db = new Store(root);
        await Deliver(db, source);
        File.Move(path, path + ".moved");
        await Deliver(db, source);
        var receipt = db.Start(source);
        File.Move(path, path + ".again");
        try
        {
            await db.Finish(receipt.Id, default);
            throw new Exception("Missing file verified");
        }
        catch (Fault e) when (e.Code == 409) { }
        Require(db.Get(receipt.Id).State != "Completed");
        await Deliver(db, source);
        foreach (var suffix in new[] { "", ".moved", ".again" })
            Require(File.ReadAllBytes(path + suffix).SequenceEqual(Data));
    }

    public static async Task Run()
    {
        var failures = new List<Exception>();
        foreach (
            var test in new Func<string, Task>[]
            {
                MovedBatch,
                MissingManifest,
                ProtectRecoveryData,
                UnicodeNames,
                MovedLive,
            }
        )
        {
            var root = Directory.CreateTempSubdirectory();
            try
            {
                await test(root.FullName);
                Console.WriteLine($"{test.Method.Name} passed");
            }
            catch (Exception e)
            {
                Console.WriteLine($"{test.Method.Name} FAILED: {e.Message}");
                failures.Add(e);
            }
            finally
            {
                root.Delete(true);
            }
        }
        if (failures.Count > 0)
            throw new AggregateException(failures);
    }
}
