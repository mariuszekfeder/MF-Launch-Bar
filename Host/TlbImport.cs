using System.Xml;
using System.Xml.Linq;

internal static class TlbImport
{
    internal static string QuickLaunch => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.ApplicationData), "Microsoft", "Internet Explorer", "Quick Launch");

    internal static void ApplyMenu(Layout l)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string section = "";
        foreach (var raw in File.ReadLines(Path.Combine(QuickLaunch, "setup.ini")))
        {
            var line = raw.Trim();
            if (line.StartsWith('[')) { section = line; continue; }
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length != 2) continue;
            values[section + pair[0]] = pair[1];
            values[pair[0]] = pair[1];
        }
        int Number(string key, int fallback) => int.TryParse(values.GetValueOrDefault(key), out int value) ? value : fallback;
        l.MenuSize = Math.Clamp(Number(Number("LargeIconsInMenus", 1) == 1 ? "LargeIconsSize" : "SmallIconsSize", 32), 16, 64);
        l.MenuCaptions = Number("ShowCaption", 1) != 0 && Number("hideCaptionText", 0) == 0;
        l.MenuFont = values.GetValueOrDefault("[menu font]FaceName", l.MenuFont);
        l.CaptionFont = values.GetValueOrDefault("[menu caption font]FaceName", l.CaptionFont);
        l.MenuPoints = Math.Clamp(Number("[menu font]Size", 14), 7, 28);
        l.CaptionPoints = Math.Clamp(Number("[menu caption font]Size", 15), 7, 28);
    }

    internal static List<FolderLink> Read(string path)
    {
        var order = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var xml = Path.Combine(path, "tlbdata.xml");
        if (File.Exists(xml))
        {
            try
            {
                using var reader = XmlReader.Create(xml, new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = 4000000
                });
                var layout = XDocument.Load(reader).Root?.Element("folder")?.Element("layout");
                foreach (var item in layout?.Elements("item") ?? [])
                    if ((string?)item.Attribute("name") is string name) order.TryAdd(name, order.Count);
            }
            catch (XmlException) { order.Clear(); }
        }
        // XML ustala wyłącznie kolejność. Ścieżki pochodzą z wybranego folderu.
        return new DirectoryInfo(path).EnumerateFileSystemInfos()
            .Where(x => !x.Attributes.HasFlag(FileAttributes.ReparsePoint) &&
                (x is DirectoryInfo || x.Extension.ToLowerInvariant() is ".lnk" or ".url" or ".appref-ms"))
            .OrderBy(x => order.GetValueOrDefault(x.Name, int.MaxValue))
            .ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(x => new FolderLink(x is DirectoryInfo ? x.Name : Path.GetFileNameWithoutExtension(x.Name),
                x.FullName, x is DirectoryInfo, Tlb: true)).ToList();
    }

    // Only the edited branch becomes local. Keep its original path for import deduplication.
    internal static Action Localize(List<FolderLink> parent, FolderLink folder, List<FolderLink> children, Action? outer)
    {
        return () =>
        {
            int index=parent.FindIndex(x=>x.BarId==folder.BarId);
            if(index<0)throw new IOException(UiText.Get("Podmenu zostało zmienione. Otwórz je ponownie."));
            parent[index]=parent[index] with {Children=children};
            outer?.Invoke();
        };
    }

    internal static int Merge(Layout layout, string path)
    {
        var links = Read(path);
        string name = new DirectoryInfo(path).Name;
        if (links.Count == 0) throw new InvalidDataException(UiText.Format("W folderze „{name}” nie znaleziono skrótów ani podfolderów.", "W folderze „{0}” nie znaleziono skrótów ani podfolderów.", name));
        var groups = layout.Bar.Groups;
        int index = groups.FindIndex(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
        if (index < 0) { index = groups.Count; groups.Add(new FolderGroup(name, [])); }
        var target = groups[index].Folders;
        var known = target.Select(x => x.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        target.AddRange(links.Where(x => known.Add(x.Path)));
        layout.Opt("Grupy").Enabled = true;
        return index;
    }
}


