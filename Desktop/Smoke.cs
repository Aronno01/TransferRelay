#if PREVIEW
using Avalonia.Controls;
using Avalonia.Threading;

namespace TransferRelay.Desktop;

partial class Shell
{
    internal void PreviewSend()
    {
        Width = 900;
        Height = 640;
        reduce.IsChecked = true;
        direction.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        if (!sending || toggle.Content as string != "Choose files" || destination.IsVisible)
            throw new Exception("Send navigation failed");
    }

    internal void SmokeTest()
    {
        void RunToggle()
        {
            var task = Toggle();
            var until = DateTime.UtcNow.AddSeconds(15);
            while (!task.IsCompleted && DateTime.UtcNow < until)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(10);
            }
            if (!task.IsCompleted)
                throw new TimeoutException();
            task.GetAwaiter().GetResult();
        }
        var temp = Directory.CreateTempSubdirectory();
        try
        {
            var source = Path.Combine(temp.FullName, "Sample.txt");
            File.WriteAllText(source, "Synthetic preview");
            selection = [source];
            RefreshDirection();
            folder.Text = temp.FullName;
            port.Text = "18790";
            trust.IsChecked = true;
            RunToggle();
            if (
                !qr.IsVisible
                || !copy.IsVisible
                || direction.IsVisible
                || !server.Link.Contains(":18790/#")
            )
                throw new Exception("Sharing failed");
            RunToggle();
            if (qr.IsVisible || selection.Length != 0 || server != null || !direction.IsVisible)
                throw new Exception("Stop failed");
            direction.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            if (sending || !destination.IsVisible)
                throw new Exception("Receive navigation failed");
            trust.IsChecked = true;
            RunToggle();
            if (!qr.IsVisible || toggle.Content as string != "Stop Receiving")
                throw new Exception("Receiver failed");
            RunToggle();
            Console.WriteLine("Headless send, stop, receive and stop passed");
        }
        finally
        {
            temp.Delete(true);
        }
    }
}
#endif
