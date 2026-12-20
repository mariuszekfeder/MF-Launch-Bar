global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Windows;
global using System.Windows.Media;
global using System.Windows.Controls;
global using System.Windows.Input;
global using System.Windows.Threading;
global using System.Windows.Interop;
global using System.Windows.Media.Imaging;
global using System.Runtime.InteropServices;
global using System.Text.Json;
global using System.Diagnostics;
global using Forms = System.Windows.Forms;
global using static UI;
global using static UiText;

public class Layout
{
    public Dictionary<string,ButtonLook> ButtonLooks {get;set;}=[];
    public DesktopOptions Desktop {get;set;}=new();
    public Settings Bar { get; set; } = new() { Alignment = 1 };
    public int Edge { get; set; } = 1;
    public string Name { get; set; } = "Pasek główny";
    public string PlacesName { get; set; } = "Miejsca";
    public LabelFont? PlacesFont {get;set;}
    public bool PlacesLabel { get; set; } = true;
    public byte[]? PlacesIcon { get; set; }
    public bool Animate { get; set; } = true;
    public int Delay { get; set; } = 1600;
    public MenuPreferences Menu { get; set; } = new();
    public int MenuHoverDelay { get; set; } = 400;
    public int MenuSwitchDelay { get; set; } = 850;
    public string MenuFont { get; set; } = "Segoe UI";
    public double MenuPoints { get; set; } = 10;
    public string CaptionFont { get; set; } = "Segoe UI";
    public double CaptionPoints { get; set; } = 12;
    public bool MenuCaptions { get; set; } = true;
    public int MenuSize { get; set; } = 32;
    public bool ShortcutArrows { get; set; }
    public bool Tips { get; set; } = true;
    public bool Glass { get; set; } = true;
    public bool Shadow { get; set; } = true;
    public int? Background { get; set; }
    public int? Ink { get; set; }
    public BarSkin? ActiveMenuSkin() => Bar.SkinBar ? Skin(Bar.ActiveSkin) : null;
    public Dictionary<string, Options> Modules { get; set; } = [];
    public Dictionary<string, Look> Looks { get; set; } = [];
    public List<string> SideOrder {get;set;}=[];
    public int SideLength {get;set;}
    public int SideWidth {get;set;}=172;
    public int SideColumns {get;set;}=1;
    public int SideNst {get;set;}
    public int TagColor {get;set;}=0x13baab;
    public int TagSize {get;set;}=4;
    public bool Acrylic {get;set;}
    public int Highlight {get;set;}=0x4583AD;
    public bool WrapLabels {get;set;}=true;
    public int MinLength { get; set; }
    public List<string> ItemOrder { get; set; } = [];
    public List<string> Order { get; set; } = ["Zegar", "Dyski", "Miejsca", "Grupy", "Skróty"];
    public Options Opt(string key)
    {
        if (!Modules.TryGetValue(key, out var o)) Modules[key] = o = new()
        {
            Enabled = key switch
            {
                "Zegar" => Bar.ShowClock,
                "Dyski" => Bar.ShowDrives,
                "Miejsca" => Bar.ShowPlaces,
                "Grupy" or "Skróty" => true,
                _ => false
            }
        };
        return o;
    }
    public void Switch(string? name)
    {
        if (Bar.ActiveSkin == name) return;
        Looks[Bar.ActiveSkin ?? ""] = new(Background, Ink, Glass, Shadow);
        bool fresh = name != null && !Bar.Appearances.ContainsKey(name);
        Bar.SelectSkin(name);
        if (fresh) Bar.SkinBar = Bar.SkinMenu = true;
        var l = Looks.GetValueOrDefault(name ?? "") ?? new Look(null, null, true, true);
        (Background, Ink, Glass, Shadow) = (l.Background, l.Ink, l.Glass, l.Shadow);
    }
    public BarSkin? Skin(string? id) => Bar.Skins.FirstOrDefault(x => x.Name == id);
}
public record Look(int? Background, int? Ink, bool Glass, bool Shadow);
public record SkinPack(BarSkin Skin, Look Colors, SkinAppearance Style);
public class Profile
{
    public List<Layout> Bars { get; set; } = [new()];
    public string? InterfaceLanguage { get; set; }
    public bool Hotkey { get; set; } = true;
    public bool AutoBackup { get; set; } = true;
    internal static string BackupDir => Path.Combine(Program.Home,"Kopie zapasowe");
    internal static string BackupPath(string type) =>
        Path.Combine(BackupDir,$"{type} {DateTime.Now:yyyy-MM-dd HH-mm-ss-fffffff}.json");
    internal static void Map(List<FolderLink> links,Func<FolderLink,FolderLink> convert)
    {
        for(int i=0;i<links.Count;i++)
        {
            var link=links[i];
            if(link.Children!=null) Map(link.Children,convert);
            else if(!link.Divider) links[i]=convert(link);
        }
    }
    public static Profile Read(string path) => Parse(File.ReadAllText(path));
    internal static Profile Parse(string json, Func<FolderLink,FolderLink>? resolve = null)
    {
        var p = JsonSerializer.Deserialize<Profile>(json);
        if (p?.Bars == null || p.Bars.Count == 0) throw new InvalidDataException(UiText.Get("Brak pasków w profilu."));
        foreach (var l in p.Bars)
        {
            var b = l.Bar;
            if(resolve!=null)
            {
                Map(b.Pins,resolve);
                foreach(var group in b.Groups) Map(group.Folders,resolve);
            }
            if (l.Edge is < 0 or > 3 || b?.Clock == null || b.Disks?.Rules == null || b.Groups == null || b.Pins == null ||
                l.Menu?.Commands == null || l.Menu.Favorites==null || l.Menu.HiddenTools==null || l.Menu.Widths==null || l.Menu.Gaps==null || l.Modules == null || l.SideOrder == null || l.ItemOrder == null || l.Order == null || l.ButtonLooks==null || l.Desktop==null || l.Looks == null || b.Skins == null || b.Appearances == null ||
                l.Modules.Values.Any(v => v?.Values == null) || b.Groups.Any(g => g?.Folders == null) ||
                b.Pins.Any(x=>x.Children!=null))
                throw new InvalidDataException(UiText.Get("Niepoprawny profil."));
            FolderLink Validate(FolderLink x) => !string.IsNullOrEmpty(x.Path) && Strip.ValidPath(x.Path) ? x : throw new InvalidDataException(UiText.Get("Nieprawidłowa ścieżka skrótu."));
            Map(b.Pins,Validate);
            foreach(var group in b.Groups) Map(group.Folders,Validate);
            foreach (var s in b.Skins) CheckSkin(s);
            if (l.PlacesIcon != null) { using var image = BarSkin.Decode(l.PlacesIcon); }
            l.Order = l.Order.Distinct().ToList();
        }
        return p;
    }
    public static void CheckSkin(BarSkin s)
    {
        foreach (var bytes in new[] { s.Top, s.Bottom, s.Menu, s.Button, s.Caption, s.Arrow, s.CloseIcon })
            if (bytes is { Length: > 0 }) { using var image = BarSkin.Decode(bytes); }
    }
    public void Save(string path)
    {
        string? previous=null;
        string data=JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        if (File.Exists(path) && string.Equals(Path.GetFullPath(path),Path.GetFullPath(Program.FileName),StringComparison.OrdinalIgnoreCase))
        {
            previous = File.ReadAllText(path);
            if(previous==data) return;

            if(Program.Current.AutoBackup) File.Copy(path,BackupPath("Automatyczna"));
        }
        string temp = path + ".tmp";
        File.WriteAllText(temp,data);
        File.Move(temp, path, true);
        if(previous!=null)Program.Remember(previous);
    }
    public static T Clone<T>(T obj) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(obj))!;
}
static partial class Program
{
    public static string Home = AppContext.BaseDirectory;
    public static string FileName => Path.Combine(Home, "Ustawienia", "paski.json");
    public static Dictionary<string, Type> Types = [];
    public static Profile Current = new();
    static List<BarWindow> bars = [];
    static Forms.NotifyIcon? tray;
    static System.Drawing.Icon? trayIcon;
    internal static System.Drawing.Icon TrayIcon()
    {
        using var stream = Application.GetResourceStream(new Uri("MF.ico", UriKind.Relative)).Stream;
        using var icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
        return (System.Drawing.Icon)icon.Clone();
    }
    static Editor? editor;
    public static bool Testing;
    public static void Log(Exception e)
    {
        try { File.AppendAllText(Path.Combine(Home, "Logi", "pasek.log"), DateTime.Now + " " + e + Environment.NewLine); } catch { }
    }
    public static void Notify(string msg)
    {
        if (!Testing) tray?.ShowBalloonTip(5000, "MF Launch Bar", msg, Forms.ToolTipIcon.Info);
    }
    internal static readonly List<string> IncompatibleWidgets=[];
    public static void LoadWidgets()
    {
        foreach (var folder in Directory.GetDirectories(Path.Combine(AppContext.BaseDirectory, "Wtyczki")))
        {
            var id = Path.GetFileName(folder) switch
            {
                "Dźwięk" => "Dzwiek",
                "Sieć" => "Siec",
                var name => name
            };
            var file = Path.Combine(folder, id + ".dll");
            if (!File.Exists(file)) continue;
            try
            {
                var asm = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(file);
                Types[id] = asm.GetExportedTypes().Single(t => typeof(IWidget).IsAssignableFrom(t) && !t.IsAbstract);
            }
            catch (Exception e) { IncompatibleWidgets.Add(id);Log(e); }
        }
    }
    public static IWidget Plugin(string id) => (IWidget)Activator.CreateInstance(Types[id])!;
    public static void Init(Layout l)
    {
        foreach (var id in Types.Keys.OrderBy(x => x).Concat(new[] { "Miejsca", "Grupy", "Skróty", "WindowsList", "WindowsTools" }))
        {
            if (!l.Order.Contains(id)) l.Order.Add(id);
            if (l.Opt(id).Interval <= 0) l.Opt(id).Interval = Types.ContainsKey(id) ? Plugin(id).Seconds : 1;
        }
    }
    [STAThread]
    static int Main(string[] args)
    {
        Testing = args.Contains("--sprawdz");
        using var mutex = new System.Threading.Mutex(true, @"Local\PasekDyskow2" + (Testing ? Guid.NewGuid().ToString() : ""), out bool first);
        if (!first) return 0;
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        System.Threading.SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));
        try
        {
            if (Testing) Home = Directory.CreateTempSubdirectory("pasek2-").FullName;
            foreach (string dir in new[] { "Ustawienia", "Profile", "Kopie zapasowe", "Skórki", "Ikony", "Logi", "Wtyczki" }) Directory.CreateDirectory(Path.Combine(Home, dir));
            AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) Log(ex); };
            LoadWidgets();
            if (Testing)
            {
                AppDomain.CurrentDomain.UnhandledException += (_, e) => File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "test.txt"), e.ExceptionObject.ToString());
                app.DispatcherUnhandledException += (_, e) => { File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "test.txt"), e.Exception.ToString()); Environment.Exit(3); };
                UiText.Configure("pl");
                return Tests.Run();
            }
            app.DispatcherUnhandledException += (_, e) => { Log(e.Exception); Notify(e.Exception.Message); e.Handled = true; };
            Current = File.Exists(FileName) ? Profile.Read(FileName) : new();
            if(File.Exists(FileName)){
                string backup=Path.Combine(Profile.BackupDir,"Przed "+Updates.Installed.ToString(3)+".json");
                if(!File.Exists(backup))File.Copy(FileName,backup);
            }
            UiText.Configure(Current.InterfaceLanguage);
            try{MyIcons.Migrate(Current);}catch(Exception ex){Log(ex);}
            if(args is ["--migrate-tlb"])
            {
                if(Access.Locked || !File.Exists(FileName))return 4;
                var converted=Independent.Migrate(Current);
                File.Copy(FileName,Profile.BackupPath("Przed migracją TLB"));
                converted.Save(FileName);
                return 0;
            }
            foreach (var layout in Current.Bars) Init(layout);
            if (!File.Exists(FileName) || StoredShortcut.MigrateDesktop(Current)) Current.Save(FileName);
            trayIcon = TrayIcon();
            tray = new Forms.NotifyIcon { Icon = trayIcon, Text = "MF Launch Bar 2.6.5", Visible = true, ContextMenuStrip = new() };
            tray.ContextMenuStrip.Items.Add(UiText.Get("Ustawienia…"), null, (_, _) => Edit());
            tray.ContextMenuStrip.Items.Add(UiText.Get("Zamknij pasek"), null, (_, _) => Quit());
            tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Edit(); };
            Rebuild();
            Updates.Start();
            return app.Run();
        }
        catch (Exception ex)
        {
            Log(ex);
            if (Testing || args is ["--migrate-tlb"]) File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "test.txt"), ex.ToString());
            else MessageBox.Show(ex.Message, UiText.Get("MF Launch Bar · błąd"));
            return 1;
        }
        finally { tray?.Dispose(); trayIcon?.Dispose(); if (Testing && Home != AppContext.BaseDirectory && Path.GetFileName(Home).StartsWith("pasek2-") && Path.GetDirectoryName(Home) == Path.TrimEndingDirectorySeparator(Path.GetTempPath())) { try { Directory.Delete(Home, true); } catch (IOException) { } } }
    }
    static readonly List<string> history = [];
    static bool undoing;
    public static void Remember(string json)
    {
        if (undoing) return;
        history.Add(json);
        while(history.Count>1 && (history.Count>15 || history.Sum(x=>(long)x.Length)>32L*1024*1024))
            history.RemoveAt(0);
    }
    public static bool CanUndo => history.Count > 0;
    internal static void Undo()
    {
        if (Editing || !CanUndo || !Access.Check() || editor != null) return;
        undoing=true;
        try
        {
            Commit(Profile.Parse(history[^1]));
            history.RemoveAt(history.Count-1);
        }
        finally { undoing=false; }
    }
    public static void Quit() { Application.Current.Shutdown(); }
    public static void Edit(Layout? l = null, int section = 0, int group = -1)
    {
        if(Editing){Notify(T("Zapisz lub anuluj edycję paska.","Save or cancel toolbar editing."));return;}
        if (editor != null) { editor.WindowState = WindowState.Normal; editor.Activate(); return; }
        if(!Access.Check())return;
        editor = new Editor(Profile.Clone(Current), l == null ? 0 : Math.Max(0, Current.Bars.IndexOf(l)), section, group);
        editor.Closed += (_, _) => editor = null;
        if(Testing) { editor.WindowStartupLocation=WindowStartupLocation.Manual; editor.Left=-12000; editor.Top=-12000; editor.ShowInTaskbar=false; editor.ShowActivated=false; }
        editor.ShowDialog();
    }
    public static void Commit(Profile next)
    {
        foreach(var layout in next.Bars) Init(layout);
        if(JsonSerializer.Serialize(Current)==JsonSerializer.Serialize(next)) return;
        next.Save(FileName);
        Strip.ClearClipboard();
        Current = next;
        Rebuild();
    }
    public static void SaveLater()
    {
        SaveLayout();
        Application.Current.Dispatcher.InvokeAsync(()=>Rebuild(true), DispatcherPriority.Background);
    }
    static void Rebuild(bool directEdit=false)
    {
        while(bars.Count>Current.Bars.Count)
        {
            bars[^1].Close();
            bars.RemoveAt(bars.Count-1);
        }
        // Release the single native NST panel before moving it to another bar.
        foreach(int i in Enumerable.Range(0,Current.Bars.Count)
            .OrderBy(i=>Current.Bars[i].Modules.GetValueOrDefault("NetSpeedTray")?.Enabled==true))
        {
            var layout=Current.Bars[i];
            Init(layout);
            if(i>=bars.Count) continue;
            var w=bars[i];
            if(w.Layout!=layout && JsonSerializer.Serialize(w.Layout)==JsonSerializer.Serialize(layout))
            {
                Current.Bars[i]=layout=w.Layout;
                if(!directEdit && w.KeysEnabled==(i==0 && Current.Hotkey)) continue;
            }
            w.Update(layout,i==0 && Current.Hotkey);
        }
        while(bars.Count<Current.Bars.Count)
        {
            var w=new BarWindow(Current.Bars[bars.Count],bars.Count==0 && Current.Hotkey);
            bars.Add(w);
            w.Show();
        }
    }
}





