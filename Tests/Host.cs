using TransferRelay.Core;
using TransferRelay.Server;

public static class Host
{
    public static async Task Share(string[] files)
    {
        await using var server = new Receiver(files, Receiver.Addresses().First(), 18788);
        await server.Start();
        Console.WriteLine(server.Link);
        await Console.In.ReadLineAsync();
    }

    public static async Task Run(string folder)
    {
        var db = new Store(folder);
        await using var server = new Receiver(db, Receiver.Addresses().First(), 18787);
        await server.Start();
        Console.WriteLine(server.Link);
        await Console.In.ReadLineAsync();
    }
}
