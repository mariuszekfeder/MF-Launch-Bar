using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Runtime.InteropServices;
using System.Diagnostics;

public sealed class Dyski : IWidget
{
    public string Name => UiText.Get("Dyski");
    public int Seconds => 3;
    public Field[] Fields => [new("io", UiText.Get("Odczyt i zapis (MB/s)"), "False")];
    Context c = null!;
    UniformGrid panel = new();
    readonly Dictionary<string, (long r, long w, long time)> history = new();
    readonly List<Action<DriveSpace>> updates = [];
    string roots = "";
    static DriveSpace[] latest = [];
    bool stopped, busy;
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string path, uint access, uint share, nint sa, uint mode, uint flags, nint template);
    [DllImport("kernel32.dll")]
    static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle handle, uint command, nint input, int size, [Out] long[] data, int length, out int returned, nint async);
    string Rates(string root)
    {
        if (!c.Options.Flag("io")) return "";
        using var h = CreateFile(@"\\.\" + root[..2], 0, 7, 0, 3, 0, 0);
        long[] counters = new long[32];
        if (h.IsInvalid || !DeviceIoControl(h, 0x70020, 0, 0, counters, 256, out int n, 0) || n < 16) return "  —";
        long t = Environment.TickCount64;
        bool ok = history.TryGetValue(root, out var prev);
        history[root] = (counters[0], counters[1], t);
        if (!ok || t == prev.time) return "  …";
        double scale = 1000d / 1048576 / (t - prev.time);
        return $"  ↓{Math.Max(0, counters[0] - prev.r) * scale:0.0} ↑{Math.Max(0, counters[1] - prev.w) * scale:0.0}";
    }
    public FrameworkElement Create(Context context)
    {
        c = context;
        if (latest.Length > 0) Update(latest.Where(c.Bar.Disks.Visible).Select(d => (d, "")).ToArray(), c.Bar.Disks);
        Tick(); return panel;
    }
    public void Stop() => stopped = true;
    public void Tick()
    {
        if (busy || stopped) return;
        busy = true;
        var o = c.Bar.Disks with { Rules = new(c.Bar.Disks.Rules) };
        var dispatcher = panel.Dispatcher;
        // Nigdy nie dotykaj kontrolek z wątku odczytującego dyski.
        _ = System.Threading.Tasks.Task.Run(() =>
        {
            var all = DriveSpace.Read();
            return (all, visible: all.Where(o.Visible).Select(d => (d, rate: Rates(d.Root))).ToArray());
        }).ContinueWith(task =>
        {
            Exception? error = task.Exception?.GetBaseException();
            if (dispatcher.HasShutdownStarted) return;
            dispatcher.InvokeAsync(() =>
            {
                try
                {
                    if (stopped) return;
                    if (error != null) throw error;
                    latest = task.Result.all;
                    Update(task.Result.visible, o);
                }
                catch (Exception e) { panel.ToolTip = e.Message; panel.Tag = e; }
                finally { busy = false; }
            });
        }, System.Threading.Tasks.TaskScheduler.Default);
    }
    void Update((DriveSpace d, string rate)[] data, DiskOptions o)
    {
        string key = string.Join("|", data.Select(x => x.d.Root));
        if (key != roots)
        {
            roots = key; panel.Children.Clear(); updates.Clear();
            int side=c.Launcher?.Direction==Orientation.Vertical ? Math.Clamp(c.Options.Num("sideColumns",1),1,3) : 0;
            panel.Rows = side==0 ? Math.Clamp(o.Rows, 1, Math.Max(1, data.Length)) : Math.Max(1,(data.Length+side-1)/side);
            panel.Columns = Math.Max(1, (data.Length + panel.Rows - 1) / panel.Rows);
            for (int i = 0; i < data.Length; i++) updates.Add(Build());
            for (int i = 0; i < panel.Rows * panel.Columns; i++)
            {
                int j = i % panel.Columns * panel.Rows + i / panel.Columns;
                panel.Children.Add(j < data.Length ? buttons[j] : new Border());
            }
            buttons.Clear();
        }
        for (int i = 0; i < data.Length; i++) { rateText = data[i].rate; updates[i](data[i].d); }

    }
    string rateText = "";
    readonly List<Button> buttons = [];
    static Brush Paint(int v) => new SolidColorBrush(Color.FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v));
    Action<DriveSpace> Build()
    {
        var o = c.Bar.Disks;
        string root = "";
        var b = c.Button("", () => c.Open(root)); buttons.Add(b);
        var box = new DockPanel { MinHeight = Math.Clamp(o.Height, 14, 100) };
        var caption = new TextBlock
        {
            FontFamily = new FontFamily(o.FontName),
            FontSize = Math.Clamp(o.Points, 6, 60) * 4 / 3,
            FontWeight = o.Style.HasFlag(System.Drawing.FontStyle.Bold) ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = o.Style.HasFlag(System.Drawing.FontStyle.Italic) ? FontStyles.Italic : FontStyles.Normal,
            VerticalAlignment = VerticalAlignment.Center
        };
        bool vertical = o.Graph == 1;
        var fill = new Border { CornerRadius = new CornerRadius(1) };
        var track = new Grid { Background = Paint(o.UsedColor ?? 0x52667A), Margin = new Thickness(3) };
        track.Children.Add(fill);
        if (vertical) { track.Width = 5; fill.VerticalAlignment = VerticalAlignment.Bottom; }
        else { track.Height = 4; fill.HorizontalAlignment = HorizontalAlignment.Left; }
        DockPanel.SetDock(track, vertical ? Dock.Right : Dock.Bottom);
        if (o.Graph != 0) box.Children.Add(track);
        var letter = new TextBlock
        {
            FontFamily = caption.FontFamily, FontSize = caption.FontSize,
            FontWeight = caption.FontWeight, FontStyle = caption.FontStyle,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, Math.Clamp(o.LetterGap, 0, 24), 0)
        };
        if (o.Letter) box.Children.Add(letter);
        box.Children.Add(caption); b.Content = box; b.Padding = new Thickness(5, 0, 5, 0);
        double fraction = 0;
        void Scale() { if (vertical) fill.Height = track.ActualHeight * fraction; else fill.Width = track.ActualWidth * fraction; }
        track.SizeChanged += (_, _) => Scale();
        return d =>
        {
            root = d.Root; b.Tag=d; b.ToolTip = d.Details;
            letter.Text = d.Root[..1];
            caption.Text = o.Caption(d, separateLetter: true) + rateText;
            caption.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            caption.MinWidth = Math.Max(caption.MinWidth, Math.Ceiling(caption.DesiredSize.Width));
            fraction = d.Fraction;
            fill.Background = Paint(o.Alarm(d) ? o.AlarmColor : o.FreeColor ?? 0x8EE79C);
            if (o.Alarm(d)) letter.Foreground = caption.Foreground = fill.Background;
            else { letter.ClearValue(TextBlock.ForegroundProperty); caption.ClearValue(TextBlock.ForegroundProperty); }
            Scale();
        };
    }
}
