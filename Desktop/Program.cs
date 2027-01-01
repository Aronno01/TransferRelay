using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using QRCoder;
using TransferRelay.Core;
using TransferRelay.Server;
#if PREVIEW
using Avalonia.Headless;
#endif

namespace TransferRelay.Desktop;

public class App : Application
{
    [STAThread]
    public static void Main(string[] args)
    {
        var b = AppBuilder.Configure<App>();
#if PREVIEW
        b.UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();
        var w = new Shell();
        w.Show();
        for (int i = 0; i < 60; i++)
        {
            Dispatcher.UIThread.RunJobs();
            System.Threading.Thread.Sleep(15);
        }
        Directory.CreateDirectory("dist/preview");
        w.CaptureRenderedFrame().Save("dist/preview/desktop.png");
        w.PreviewSend();
        for (int i = 0; i < 30; i++)
        {
            Dispatcher.UIThread.RunJobs();
            System.Threading.Thread.Sleep(15);
        }
        w.CaptureRenderedFrame().Save("dist/preview/send.png");
        if (args.Contains("--smoke"))
            w.SmokeTest();
        w.Close();
#else
        b.UsePlatformDetect().StartWithClassicDesktopLifetime(args);
#endif
    }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            d.MainWindow = new Shell();
        base.OnFrameworkInitializationCompleted();
    }
}

record Preferences(string Folder, string Address = "", int Port = 8787, bool Reduce = false);

partial class Shell : Window
{
    static readonly IBrush Ink = Brush.Parse("#203B46"),
        Muted = Brush.Parse("#52646B"),
        Line = Brush.Parse("#DFE2DE"),
        Paper = Brush.Parse("#FFFDF9");

    static Stream Asset(string n) =>
        AssetLoader.Open(new Uri("avares://TransferRelay/Assets/" + n));

    static TextBlock T(string text, double size = 14, bool bold = false) =>
        new()
        {
            Text = text,
            FontSize = size,
            FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = bold ? Ink : Muted,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        };

    static StackPanel Stack(double gap, params Control[] children)
    {
        var p = new StackPanel { Spacing = gap };
        foreach (var c in children)
            p.Children.Add(c);
        return p;
    }

    static StackPanel Row(params Control[] children)
    {
        var p = Stack(12, children);
        p.Orientation = Orientation.Horizontal;
        return p;
    }

    static Border Box(Control child) =>
        new()
        {
            Child = child,
            Padding = new Thickness(22),
            BorderBrush = Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(16),
            Background = Brushes.White,
        };

    static Grid Split(Control left, Control right, string cols = "*,Auto")
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions(cols), ColumnSpacing = 22 };
        Grid.SetColumn(right, 1);
        g.Children.Add(left);
        g.Children.Add(right);
        return g;
    }

    [DllImport("user32.dll")]
    static extern bool SystemParametersInfo(uint action, uint param, out int enabled, uint flags);

    bool Motion =>
        reduce.IsChecked != true
        && (
            !OperatingSystem.IsWindows()
            || !SystemParametersInfo(0x1042, 0, out int enabled, 0)
            || enabled != 0
        );

    void Fade(Control c, int ms)
    {
        c.Transitions = null;
        c.Opacity = Motion ? 0 : 1;
        if (Motion)
            c.Transitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(ms),
                    Easing = new CubicEaseOut(),
                },
            };
        c.Opacity = 1;
    }

    Button B(string name, Func<Task> action, bool primary = false)
    {
        var b = new Button
        {
            Content = name,
            Background = primary ? Ink : Brush.Parse("#EEF1EF"),
            Foreground = primary ? Brushes.White : Ink,
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(17, 10),
            MinHeight = 40,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        b.PropertyChanged += (_, e) =>
        {
            if (e.Property == Button.IsPressedProperty && Motion)
            {
                b.Transitions = new Transitions
                {
                    new DoubleTransition
                    {
                        Property = OpacityProperty,
                        Duration = TimeSpan.FromMilliseconds(b.IsPressed ? 130 : 200),
                    },
                };
                b.Opacity = b.IsPressed ? .72 : 1;
            }
        };
        b.Click += async (_, _) =>
        {
            message.Text = "";
            try
            {
                await action();
            }
            catch (Exception e)
            {
                message.Text =
                    e is Fault
                        ? e.Message
                        : "Check folder access, free space, adapter and port. Try again.";
            }
        };
        return b;
    }

    readonly CheckBox trust = new() { Content = "I trust this private network" },
        reduce = new() { Content = "Reduce motion" };
    readonly TextBlock folder = T("Choose a local folder"),
        message = T(""),
        network = T(""),
        headline = T("Ready to receive", 19, true);
    readonly ComboBox adapters = new() { MinWidth = 240 };
    readonly TextBox address = new() { Watermark = "Optional manual private IPv4" },
        port = new() { Width = 140 };
    readonly StackPanel list = Stack(10);
    readonly ContentControl body = new();
    readonly Image qr = new() { Width = 184, Height = 184 };
    readonly Button toggle,
        copy,
        direction,
        chooseFiles;
    readonly TextBlock section = T("Incoming files", 17, true),
        hint = T("", 13);
    readonly ListBox outgoing = new() { MaxHeight = 230 };
    readonly Control destination;
    string[] selection = [];
    bool sending;
    readonly Control home,
        settings;
#if PREVIEW
    readonly string config = Path.GetFullPath("dist/preview/settings.json");
#else
    readonly string config = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TransferRelay",
        "settings.json"
    );
#endif
    Receiver server;
    readonly Dictionary<string, (Status state, long time, double rate)> rows = new();
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Dictionary<string, Border> cards = new();
    readonly HashSet<string> changed = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(300) };
    bool closed;
    int refreshVersion;

    void Schedule()
    {
        if (!closed && !timer.IsEnabled)
            timer.Start();
    }

    void NetworkChanged(object sender, EventArgs args) =>
        Dispatcher.UIThread.Post(async () =>
        {
            var version = ++refreshVersion;
            try
            {
                await Task.Delay(400);
                if (closed || version != refreshVersion)
                    return;
                var ips = await Task.Run(() => Receiver.Addresses().ToList());
                if (closed || version != refreshVersion)
                    return;
                if (!toggle.IsEnabled)
                {
                    NetworkChanged(null, EventArgs.Empty);
                    return;
                }
                var previous = Ip;
                if (server != null && !ips.Contains(previous))
                {
                    await Toggle();
                    message.Text = "Network disconnected. Confirm your network and start again.";
                }
                adapters.ItemsSource = ips;
                adapters.SelectedItem = ips.Contains(previous) ? previous : ips.FirstOrDefault();
                if (previous != Ip)
                    trust.IsChecked = false;
                UpdateNetwork();
            }
            catch
            {
                message.Text = "Check your network connection.";
            }
        });

    public Shell()
    {
        Width = 982;
        Height = 724;
        MinWidth = 900;
        MinHeight = 640;
        Title = "TransferRelay";
        Background = Paper;
        Foreground = Ink;
        FontFamily = new FontFamily("avares://TransferRelay/Assets#DM Sans");
        FontSize = 14;
        Icon = new WindowIcon(Asset("icon.ico"));
        var logo = new Image
        {
            Source = new Bitmap(Asset("64.png")),
            Width = 38,
            Height = 38,
        };
        var nav = Split(
            Row(logo, T("TransferRelay", 21, true)),
            Row(B("Transfers", () => ShowPage(false)), B("Settings", () => ShowPage(true)))
        );
        message.Foreground = Brush.Parse("#943B2D");
        copy = B("Copy link", async () =>
        {
            await Clipboard.SetTextAsync(server.Link);
            message.Text = "Pairing link copied.";
        });
        copy.IsVisible = false;
        toggle = B(
            "Start Receiving",
            () => sending && selection.Length == 0 ? Pick() : Toggle(),
            true
        );
        var change = B("Choose folder", async () =>
        {
            var selection = await StorageProvider.OpenFolderPickerAsync(
                new() { Title = "Receive files here" }
            );
            if (selection.FirstOrDefault()?.TryGetLocalPath() is string path)
            {
                folder.Text = path;
                rows.Clear();
                Render();
            }
        });
        var open = B("Open folder", async () =>
        {
            var path = folder.Text;
            await Task.Run(() =>
                Process.Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { path } })
            );
        });
        var placeholder = Stack(
            8,
            new Image
            {
                Source = logo.Source,
                Width = 64,
                Height = 64,
            },
            T("Pairing code", 15, true)
        );
        placeholder.HorizontalAlignment = HorizontalAlignment.Center;
        placeholder.VerticalAlignment = VerticalAlignment.Center;
        qr.IsVisible = false;
        RenderOptions.SetBitmapInterpolationMode(qr, BitmapInterpolationMode.None);
        qr.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
                placeholder.IsVisible = !qr.IsVisible;
        };
        var panel = new Border
        {
            Background = Brush.Parse("#F2F5F1"),
            CornerRadius = new CornerRadius(12),
            Width = 198,
            Height = 198,
            Child = new Grid { Children = { placeholder, qr } },
        };
        var controls = Stack(
            9,
            headline,
            network,
            T("Unencrypted HTTP · Use trusted Wi-Fi only.", 13),
            trust,
            Row(toggle, copy)
        );
        controls.VerticalAlignment = VerticalAlignment.Center;
        destination = Split(Split(T("Save to", 14, true), folder, "Auto,*"), Row(change, open));
        toggle.PropertyChanged += (_, e) =>
        {
            if (e.Property == ContentProperty || e.Property == IsEnabledProperty)
                change.IsVisible = server == null && toggle.IsEnabled;
        };
        direction = B("Send to phone", () =>
        {
            sending = !sending;
            trust.IsChecked = false;
            selection = [];
            RefreshDirection();
            Fade(home, 300);
            return Task.CompletedTask;
        });
        chooseFiles = B("Choose files", Pick);
        home = Stack(
            16,
            Split(T("Transfers", 28, true), direction),
            Box(Split(panel, controls, "Auto,*")),
            destination,
            Split(section, chooseFiles),
            hint,
            outgoing,
            list
        );
        RefreshDirection();
        var advanced = Stack(8, T("Manual override", 14, true), address, T("Port", 14, true), port);
        advanced.IsVisible = false;
        var expand = B("Advanced network settings", () =>
        {
            advanced.IsVisible = !advanced.IsVisible;
            Fade(advanced, 260);
            return Task.CompletedTask;
        });
        settings = Stack(
            16,
            T("Settings", 28, true),
            Box(
                Stack(
                    12,
                    T("Local network", 17, true),
                    T("Choose the private IPv4 address on the same Wi-Fi as your phone."),
                    adapters,
                    expand,
                    advanced,
                    reduce,
                    B("Save and return", Save, true)
                )
            ),
            T("TransferRelay 1.1.1   ·   No telemetry   ·   Stop a session to revoke its link.")
        );
        var layout = new DockPanel { Margin = new Thickness(40, 24) };
        message.IsVisible = false;
        message.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBlock.TextProperty)
                message.IsVisible = !string.IsNullOrEmpty(message.Text);
        };
        var top = Stack(12, nav, message);
        top.Margin = new Thickness(0, 0, 18, 18);
        DockPanel.SetDock(top, Dock.Top);
        layout.Children.Add(top);
        layout.Children.Add(new ScrollViewer { Content = body });
        toggle.PropertyChanged += (_, e) =>
        {
            if (e.Property == IsEnabledProperty)
                direction.IsEnabled = chooseFiles.IsEnabled = toggle.IsEnabled;
        };
        Content = layout;
        body.Content = home;
        Render();
        toggle.IsEnabled = false;
        Opened += async (_, _) =>
        {
            try
            {
                var data = await Task.Run(() =>
                {
                    Preferences p = new(
                        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                    );
                    try
                    {
                        if (File.Exists(config))
                            p = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(config))
                                ?? p;
                    }
                    catch { }
                    return (p, ips: Receiver.Addresses().ToList());
                });
                var p = data.p;
                folder.Text = string.IsNullOrEmpty(p.Folder)
                    ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
                    : p.Folder;
                port.Text = p.Port.ToString();
                reduce.IsChecked = p.Reduce;
                adapters.ItemsSource = data.ips;
                adapters.SelectedItem = data.ips.Contains(p.Address)
                    ? p.Address
                    : data.ips.FirstOrDefault();
                UpdateNetwork();
            }
            catch
            {
                message.Text = "Connect to private Wi-Fi and reopen TransferRelay.";
            }
            finally
            {
                toggle.IsEnabled = true;
                Render();
            }
        };
        NetworkChange.NetworkAddressChanged += NetworkChanged;
        timer.Tick += (_, _) =>
        {
            foreach (var entry in rows.Values.ToArray())
            {
                if (
                    entry.state.State == "Receiving"
                    && clock.ElapsedMilliseconds - entry.time > 12000
                )
                    Update(entry.state with { State = "Waiting for phone" });
            }
            if (changed.Count > 0)
                Render(false);
            if (!rows.Values.Any(x => x.state.State == "Receiving"))
                timer.Stop();
        };
        Closed += (_, _) =>
        {
            closed = true;
            NetworkChange.NetworkAddressChanged -= NetworkChanged;
            timer.Stop();
            if (server != null)
                _ = server.DisposeAsync();
        };
    }

    string Ip =>
        string.IsNullOrWhiteSpace(address.Text)
            ? adapters.SelectedItem as string
            : address.Text.Trim();

    void UpdateNetwork() =>
        network.Text =
            Ip == null
                ? "Offline · Connect to private Wi-Fi."
                : (
                    server == null ? "Private network   ·   "
                    : sending ? "Sharing   ·   "
                    : "Receiving   ·   "
                )
                    + Ip
                    + " : "
                    + port.Text;

    Task ShowPage(bool prefs)
    {
        settings.IsEnabled = server == null && toggle.IsEnabled;
        if (prefs && !settings.IsEnabled)
        {
            message.Text = "Stop the transfer session to edit settings.";
            return Task.CompletedTask;
        }
        var next = prefs ? settings : home;
        if (next != body.Content)
        {
            body.Content = next;
            Fade(next, 320);
        }
        UpdateNetwork();
        return Task.CompletedTask;
    }

    async Task Save()
    {
        Store.Check(
            int.TryParse(port.Text, out int n) && n is >= 1024 and <= 65535,
            "Use a port between 1024 and 65535"
        );
        Store.Check(
            System.Net.IPAddress.TryParse(Ip, out var parsed) && Receiver.Private(parsed),
            "Connect to a private network or choose an adapter in Settings."
        );
        var p = new Preferences(folder.Text, Ip, n, reduce.IsChecked == true);
        await Task.Run(() =>
        {
            Directory.CreateDirectory(Path.GetDirectoryName(config));
            File.WriteAllText(config, JsonSerializer.Serialize(p));
        });
        await ShowPage(false);
    }

    async Task Pick()
    {
        toggle.IsEnabled = false;
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(
                new() { Title = "Share with your phone", AllowMultiple = true }
            );
            if (files.Count == 0)
                return;
            string[] paths;
            try
            {
                paths = files.Select(f => f.TryGetLocalPath()).ToArray();
            }
            finally
            {
                foreach (var file in files)
                    file.Dispose();
            }
            Store.Check(
                paths.All(p => !string.IsNullOrWhiteSpace(p)),
                "Choose local files on your PC."
            );
            selection = paths.Distinct(StringComparer.Ordinal).ToArray();
            RefreshDirection();
        }
        finally
        {
            toggle.IsEnabled = true;
        }
    }

    void RefreshDirection()
    {
        direction.Content = sending ? "Receive from phone" : "Send to phone";
        direction.IsVisible = server == null;
        chooseFiles.IsVisible = sending && server == null && selection.Length > 0;
        chooseFiles.Content = "Change files";
        list.IsVisible = destination.IsVisible = !sending;
        outgoing.IsVisible = sending && selection.Length > 0;
        outgoing.ItemsSource = selection;
        hint.IsVisible = sending;
        hint.Text =
            selection.Length == 0
                ? "Choose files on this PC, then start sharing to get a QR code."
                : "Anyone with the link can download these files until you stop sharing. Check downloads on your phone.";
        section.Text = sending
            ? (selection.Length == 0 ? "Files to share" : $"Selected files ({selection.Length})")
            : "Incoming files";
        headline.Text = sending
            ? (server == null ? "Send to your phone" : "Scan to download files")
            : (server == null ? "Ready to receive" : "Scan to send files");
        toggle.Content = sending
            ? (
                server == null
                    ? (selection.Length == 0 ? "Choose files" : "Start Sharing")
                    : "Stop Sharing"
            )
            : (server == null ? "Start Receiving" : "Stop Receiving");
        UpdateNetwork();
    }

    async Task Toggle()
    {
        toggle.IsEnabled = false;
        try
        {
            Render();
            if (server != null)
            {
                var old = server;
                server = null;
                var end = old.DisposeAsync();
                qr.IsVisible = copy.IsVisible = false;
                var previousQr = qr.Source;
                qr.Source = null;
                (previousQr as IDisposable)?.Dispose();
                trust.IsChecked = false;
                trust.IsVisible = true;
                await end;
                if (sending)
                {
                    selection = [];
                    return;
                }
                foreach (var entry in rows.Values.ToArray())
                    if (
                        entry.state.State
                        is "Ready"
                            or "Receiving"
                            or "Verifying"
                            or "Waiting for phone"
                    )
                        Update(entry.state with { State = "Interrupted" });
                return;
            }
            Store.Check(!sending || selection.Length > 0, "Choose files to share first.");
            Store.Check(trust.IsChecked == true, "Confirm that you trust this network first.");
            await Save();
            var path = folder.Text;
            var ip = Ip;
            var n = int.Parse(port.Text);
            var files = sending ? selection : null;
            var pair = await Task.Run(async () =>
            {
                var db = files != null ? null : new Store(path);
                try
                {
                    var initial = db?.Items.ToArray() ?? Array.Empty<Status>();
                    if (db != null)
                        db.Changed = s => Dispatcher.UIThread.Post(() => Update(s));
                    var receiver =
                        files != null ? new Receiver(files, ip, n) : new Receiver(db, ip, n);
                    try
                    {
                        var png = PngByteQRCodeHelper.GetQRCode(
                            receiver.Link,
                            QRCodeGenerator.ECCLevel.M,
                            8
                        );
                        await receiver.Start();
                        return (receiver, initial, png, Skipped: db?.Skipped ?? 0);
                    }
                    catch
                    {
                        await receiver.DisposeAsync();
                        throw;
                    }
                }
                catch
                {
                    db?.Dispose();
                    throw;
                }
            });
            if (closed)
            {
                await pair.receiver.DisposeAsync();
                return;
            }
            if (pair.Skipped > 0)
                message.Text = "Some recovery records could not be read. Their data was kept.";
            server = pair.receiver;
            if (!sending)
            {
                rows.Clear();
                foreach (var s in pair.initial)
                    Update(s);
                Render();
            }
            qr.Source = new Bitmap(new MemoryStream(pair.png));
            qr.IsVisible = copy.IsVisible = true;
            Fade(qr, 280);
            trust.IsVisible = false;
        }
        catch (Exception e) when (sending && e is IOException or UnauthorizedAccessException)
        {
            message.Text =
                "Check the selected files, close any editors and make sure the network port is free.";
        }
        finally
        {
            toggle.IsEnabled = true;
            RefreshDirection();
            Render();
        }
    }

    void Update(Status s)
    {
        changed.Add(s.Id);
        Schedule();
        if (s.State == "Removed")
        {
            rows.Remove(s.Id);
            return;
        }
        var now = clock.ElapsedMilliseconds;
        double rate = 0;
        if (rows.TryGetValue(s.Id, out var old) && s.Offset > old.state.Offset)
        {
            rate = (s.Offset - old.state.Offset) * 1000d / Math.Max(1, now - old.time);
            if (old.rate > 0)
                rate = .7 * old.rate + .3 * rate;
        }
        rows[s.Id] = (s, now, rate);
    }

    void Render(bool reset = true)
    {
        if (reset)
        {
            list.Children.Clear();
            cards.Clear();
            changed.Clear();
        }
        if (rows.Count == 0)
        {
            list.Children.Clear();
            cards.Clear();
            changed.Clear();
            list.Children.Add(
                T(
                    server == null
                        ? "Files you receive will appear here."
                        : "Waiting for your phone. Keep the sender page open during transfer."
                )
            );
            return;
        }
        if (cards.Count == 0)
            list.Children.Clear();
        foreach (var key in changed.Where(k => !rows.ContainsKey(k)))
            if (cards.Remove(key, out var old))
                list.Children.Remove(old);
        foreach (var (s, time, rate) in rows.Values.ToArray())
        {
            if (!reset && !changed.Contains(s.Id))
                continue;
            var label = s.State switch
            {
                "Completed" => "Verified on receipt",
                "Checksum failed" when server != null =>
                    "Checksum failed · Stop receiving to discard this partial",
                "Interrupted" => "Interrupted · Select the original on your phone",
                "Check file" => "Select the original to verify",
                _ => s.State,
            };
            string size =
                s.File.Size < 1048576
                    ? $"{s.File.Size:N0} bytes"
                    : $"{s.File.Size / 1048576d:N2} MiB";
            string desc = size + "   ·   " + label;
            if (rate > 0)
                desc += $"   ·   {rate / 1048576:F1} MiB/s";
            var bar = new ProgressBar
            {
                Height = 5,
                Maximum = Math.Max(1, s.File.Size),
                Value = s.State == "Completed" ? Math.Max(1, s.File.Size) : s.Offset,
                Foreground = Ink,
            };
            var row = Stack(5, T(s.Saved ?? s.File.Name, 15, true), T(desc, 13), bar);
            if (server == null && toggle.IsEnabled)
            {
                var forget = B(
                    s.Saved != null || s.State == "Missing file"
                        ? "Clear record"
                        : "Discard partial",
                    async () =>
                    {
                        var path = folder.Text;
                        var confirm = new Window
                        {
                            Title = "Confirm removal",
                            Width = 440,
                            Height = 180,
                            WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        };
                        confirm.Content = Box(
                            Stack(
                                14,
                                T(
                                    "Remove this transfer record and any partial data? Final files are kept."
                                ),
                                B("Confirm removal", () =>
                                {
                                    confirm.Close(true);
                                    return Task.CompletedTask;
                                })
                            )
                        );
                        if (await confirm.ShowDialog<bool>(this))
                        {
                            await Task.Run(() =>
                            {
                                using var store = new Store(path);
                                store.Forget(s.Id);
                            });
                            rows.Remove(s.Id);
                            Render();
                        }
                    }
                );
                row.Children.Add(forget);
            }
            if (cards.TryGetValue(s.Id, out var card))
                card.Child = row;
            else
            {
                cards[s.Id] = Box(row);
                list.Children.Insert(0, cards[s.Id]);
            }
        }
        changed.Clear();
    }
}
