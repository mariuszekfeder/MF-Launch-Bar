using System.Diagnostics;
using System.Text.Json;

public sealed record DriveSpace(string Root, long Free, long Total, bool Removable = false)
{
    public string Label => $"{Root[0]}  {Free / (1024d * 1024 * 1024):0.#}G";
    public string Details => $"{Root}   Wolne {Size(Free)} z {Size(Total)}";
    public double Fraction => Total > 0 ? Math.Clamp((double)Free / Total, 0, 1) : 0;
    private static string Size(long bytes) => $"{bytes / (1024d * 1024 * 1024):0.#} GB";

    public static DriveSpace[] Read()
    {
        return DriveInfo.GetDrives().Select(TryRead).OfType<DriveSpace>().ToArray();
    }

    private static DriveSpace? TryRead(DriveInfo drive)
    {
        try
        {
            if (drive.DriveType is DriveType.Fixed or DriveType.Removable or DriveType.Ram && drive.IsReady)
                return new(drive.Name, drive.AvailableFreeSpace, drive.TotalSize, drive.DriveType == DriveType.Removable);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return null;
    }
}

public sealed record LabelFont(string Name, float Points, System.Drawing.FontStyle Style);
public sealed record FolderLink(string Name, string Path, bool Browse = false, string? Arguments = null, byte[]? IconPng = null, bool Tlb = false)
{
    public string? WorkingFolder {get;init;}
    public string? Description {get;init;}
    public string? Tip {get;init;}
    public int TipDelay {get;init;} = -1;
    public bool Elevated {get;init;}
    public int LeftAction {get;init;} = 1;
    public int MiddleAction {get;init;}
    public int DoubleAction {get;init;}
    public int Spacer {get;init;}
    public int ViewMode {get;init;}
    public List<FolderLink>? Children {get;init;}
    public bool Divider {get;init;}
    public bool VerticalLine {get;init;}
    public bool BreakBefore {get;init;}
    public bool Collapsible {get;init;}
    public int Size {get;init;}
    public int? Background {get;init;}
    public int? Ink {get;init;}
    public string? Font {get;init;}
    public LabelFont? Typeface {get;init;}
    public bool IconOnly {get;init;}
    public byte[]? States {get;init;}
    public string? Apps {get;init;}
    public string BarId { get; init; } = Guid.NewGuid().ToString("N"); }
public sealed record FolderGroup(string Name, List<FolderLink> Folders, bool ShowName = true, byte[]? IconPng = null)
{
    public int Columns {get;init;}=1;
    public int ViewMode {get;init;}
    public bool IconOnly {get;init;}
    public int Size {get;init;}
    public int? Background {get;init;}
    public int? Ink {get;init;}
    public string? Font {get;init;}
    public LabelFont? Typeface {get;init;}
    public byte[]? Wallpaper {get;init;}
    public byte[]? States {get;init;}
    public string? Apps {get;init;}
    public string BarId { get; init; } = Guid.NewGuid().ToString("N"); }
public sealed record SkinAppearance(int Theme, int Radius, int Opacity, int Accent, bool Bar, bool Menu,
    string ClockFont, float ClockSize, FontStyle ClockStyle, string DiskFont, float DiskSize, FontStyle DiskStyle,
    int Height, int Graph, int? Free, int? Used, int Alarm);

public sealed class Settings
{
    public List<FolderGroup> Groups { get; set; } = [];
    public List<FolderLink> Pins { get; set; } = [];
    public int Radius { get; set; } = 24;
    public List<BarSkin> Skins { get; set; } = [];
    public bool SkinMenu { get; set; } = true;
    public bool SkinBar { get; set; } = true;

    public Dictionary<string, SkinAppearance> Appearances { get; set; } = [];

    public void SelectSkin(string? name)
    {
        if (ActiveSkin == name) return;
        var current = new SkinAppearance(Theme, Radius, OpacityPercent, Accent, SkinBar, SkinMenu,
            Clock.FontName, Clock.Points, Clock.Style, Disks.FontName, Disks.Points, Disks.Style,
            Disks.Height, Disks.Graph, Disks.FreeColor, Disks.UsedColor, Disks.AlarmColor);
        Appearances[ActiveSkin ?? ""] = current;
        ActiveSkin = name;
        var look = Appearances.GetValueOrDefault(name ?? "") ??
            Appearances.GetValueOrDefault("") ?? current;
        Theme = look.Theme;
        Radius = look.Radius;
        OpacityPercent = look.Opacity;
        Accent = look.Accent;
        SkinBar = look.Bar;
        SkinMenu = look.Menu;
        (Clock.FontName, Clock.Points, Clock.Style) = (look.ClockFont, look.ClockSize, look.ClockStyle);
        (Disks.FontName, Disks.Points, Disks.Style) = (look.DiskFont, look.DiskSize, look.DiskStyle);
        Disks.Height = look.Height;
        Disks.Graph = look.Graph;
        Disks.FreeColor = look.Free;
        Disks.UsedColor = look.Used;
        Disks.AlarmColor = look.Alarm;
    }

    public Settings Draft()
    {
        var copy = (Settings)MemberwiseClone();
        copy.Disks = Disks with { Rules = new Dictionary<string, DriveRule>(Disks.Rules) };
        copy.Clock = Clock with { };
        copy.Appearances = new(Appearances);
        copy.Skins = [.. Skins];
        return copy;
    }

    public string? ActiveSkin { get; set; }
    public int Theme { get; set; }
    public bool ReserveSpace { get; set; } = true;
    public bool AutoHide { get; set; }
    public bool Bottom { get; set; }
    public int Alignment { get; set; }
    public DiskOptions Disks { get; set; } = new();
    public ClockOptions Clock { get; set; } = new();
    public bool ShowClock { get; set; } = true;
    public bool ShowDrives { get; set; } = true;
    public int FolderIconSize { get; set; } = 26;
    public int ProgramIconSize { get; set; } = 26;
    public bool ShowLabels { get; set; }
    public bool ShowPlaces { get; set; } = true;
    public bool Seconds { get; set; } = true;
    public int Accent { get; set; } = Color.FromArgb(255, 104, 93).ToArgb();
    public int OpacityPercent { get; set; } = 100;
    public bool AlwaysOnTop { get; set; } = true;
    public string? ScreenName { get; set; }

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PasekDyskow", "ustawienia.json");

    public static Settings Read(string path)
    {
        if (!File.Exists(path)) return new();
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Groups", out _))
            throw new JsonException(UiText.Get("Plik nie zawiera układu paska."));
        var result = root.Deserialize<Settings>()!;
        if (result.Disks?.Rules == null || result.Clock == null || result.Disks.Rules.Values.Any(v => v == null))
            throw new JsonException(UiText.Get("Nieprawidłowe ustawienia dysków lub zegara."));
        static bool Invalid(FolderLink link) => link == null || string.IsNullOrWhiteSpace(link.Name)
            || string.IsNullOrWhiteSpace(link.Path) || !Path.IsPathFullyQualified(link.Path);
        if (result.Appearances == null || result.Appearances.Values.Any(v => v == null))
            throw new JsonException(UiText.Get("Nieprawidłowe ustawienia wyglądu."));
        if (result.Skins == null || result.Skins.Any(s => s == null || string.IsNullOrWhiteSpace(s.Name) || s.Top == null))
            throw new JsonException(UiText.Get("Nieprawidłowa skórka."));
        try
        {
            foreach (var group in result.Groups ?? [])
            {
                if (group?.IconPng == null) continue;
                using var icon = BarSkin.Decode(group.IconPng);
            }
            foreach (var skin in result.Skins)
                foreach (var png in new[] { skin.Top, skin.Bottom, skin.Menu, skin.Button })
                {
                    if (png == null || (png == skin.Top && png.Length == 0)) continue;
                    using var check = BarSkin.Decode(png);
                }
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
        {
            throw new JsonException(UiText.Get("Nieprawidłowa grafika w skórce."), ex);
        }
        if (result.Pins == null || result.Pins.Any(Invalid) || result.Groups == null ||
            result.Groups.Any(group => group == null || string.IsNullOrWhiteSpace(group.Name)
                || group.Folders == null || group.Folders.Any(Invalid)))
            throw new JsonException(UiText.Get("Nieprawidłowa grupa lub skrót w pliku ustawień."));
        return result;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, path, overwrite: true);
    }
}

