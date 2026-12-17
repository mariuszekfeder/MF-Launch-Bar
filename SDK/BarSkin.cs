using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using System.Buffers.Binary;

public sealed record BarSkin(string Name, byte[] Top, byte[]? Bottom, int? TextColor,
    string? Author = null, byte[]? Menu = null, int? MenuText = null, int[]? MenuEdges = null,
    int[]? TopEdges = null, int[]? BottomEdges = null, byte[]? Button = null, int ButtonStates = 1,
    byte[]? Caption = null, int[]? CaptionEdges = null, int? CaptionColor = null,
    int[]? MenuPadding = null, bool TileMenu = false, byte[]? Arrow = null, byte[]? CloseIcon = null)
{
    public static Bitmap Decode(byte[] png)
    {
        if (png.Length < 24 || !png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            throw new InvalidDataException(UiText.Get("Wybierz prawidłowy obraz PNG."));
        int w = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16));
        int h = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20));
        if (w <= 0 || h <= 0 || (long)w * h > 8_000_000 || w > 16384 || h > 16384)
            throw new InvalidDataException(UiText.Get("Zbyt duża grafika tła."));
        using var stream = new MemoryStream(png);
        using var image = Image.FromStream(stream, false, true);
        return new Bitmap(image);
    }

    private static byte[] Read(ZipArchiveEntry entry, int limit)
    {
        if (entry.Length > limit) throw new InvalidDataException(UiText.Get("Zbyt duży plik w skórce."));
        using var stream = entry.Open();
        byte[] bytes = new byte[(int)entry.Length];
        stream.ReadExactly(bytes);
        return bytes;
    }

    private static string? Value(ZipArchiveEntry? ini, string section, string key)
    {
        if (ini == null) return null;
        using var reader = new StreamReader(new MemoryStream(Read(ini, 256000)));
        bool active = false;
        while (reader.ReadLine() is string line)
        {
            line = line.Trim();
            if (line.StartsWith('[')) active = line.Equals("[" + section + "]", StringComparison.OrdinalIgnoreCase);
            if (!active) continue;
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0].Equals(key, StringComparison.OrdinalIgnoreCase))
                return pair[1].Trim('"');
        }
        return null;
    }

    public static List<BarSkin> Import(string path)
    {
        if (new FileInfo(path).Length > 16_000_000) throw new InvalidDataException(UiText.Get("Limit rozmiaru wynosi 16 MB."));
        var result = new List<BarSkin>();
        int total = 0;
        void Add(string name, byte[] top, byte[]? bottom, int? text)
        {
            total += top.Length + (bottom?.Length ?? 0);
            if (total > 16000000 || result.Count >= 32) throw new InvalidDataException(UiText.Get("Za dużo danych w pakiecie."));
            using var check = top.Length == 0 ? null : Decode(top);
            using var other = bottom == null ? null : Decode(bottom);
            result.Add(new(name, top, bottom, text));
        }
        string title = Path.GetFileNameWithoutExtension(path);
        if (path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            Add(title, File.ReadAllBytes(path), null, null);
            return result;
        }
        using var zip = ZipFile.OpenRead(path);
        if (zip.Entries.Count > 4096) throw new InvalidDataException(UiText.Get("Zbyt wiele plików w archiwum."));
        var folders = zip.Entries.GroupBy(e => Path.GetDirectoryName(e.FullName), StringComparer.OrdinalIgnoreCase);
        static int? ColorValue(ZipArchiveEntry ini, string section)
        {
            string? hex = Value(ini, section, "TextColor")?.Split(',')[0].Trim();
            return hex?.StartsWith("0x", StringComparison.OrdinalIgnoreCase) == true &&
                int.TryParse(hex.AsSpan(2), System.Globalization.NumberStyles.HexNumber, null, out int color) ? color : null;
        }
        var descriptions = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var ini in zip.Entries.Where(e => e.Name.Equals("tlbskin.ini", StringComparison.OrdinalIgnoreCase)))
        {
            descriptions[Value(ini, "General", "SkinName") ?? title] = ini;
        }
        foreach (var folder in folders)
        {
            ZipArchiveEntry? Find(string? name) => folder.FirstOrDefault(e => e.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            var host = Find("tlbhost.xml");
            var net = Find("NetMonSkin.ini");
            var ini = Find("tlbhost-skin.ini") ?? net;
            if (host == null && net == null) continue;
            string name = Value(ini, net == null ? "General" : "description", "SkinName") ?? title;
            ZipArchiveEntry? top, bottom = null;
            int[]? Edges(XElement? image) => image == null ? null :
                new[] { "left-width", "right-width", "top-height", "bottom-height" }
                    .Select(attr => int.TryParse((string?)image.Attribute(attr), out int n) ? n : 0).ToArray();
            int[]? topEdges = null, bottomEdges = null;
            if (host != null)
            {
                using var reader = XmlReader.Create(new MemoryStream(Read(host, 512000)),
                    new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
                var xml = XDocument.Load(reader);
                ZipArchiveEntry? Side(string edge) => Find((string?)xml.Root?.Element(edge)?.Descendants("image").FirstOrDefault()?.Attribute("src"));
                topEdges = Edges(xml.Root?.Element("top")?.Descendants("image").FirstOrDefault());
                bottomEdges = Edges(xml.Root?.Element("bottom")?.Descendants("image").FirstOrDefault());
                top = Side("top") ?? Side("bottom");
                bottom = Side("bottom");
            }
            else top = Find(Value(net, "general", "background"));
            if (top == null) continue;
            Add(name, Read(top, 4000000), bottom == null || bottom == top ? null : Read(bottom, 4000000),
                null);
            result[^1] = result[^1] with
            {
                Author = Value(ini, "general", "AuthorName") ?? Value(ini, "description", "Author"),
                TopEdges = topEdges,
                BottomEdges = bottomEdges
            };
        }
        foreach (var (name, ini) in descriptions)
        {
            int[]? Margins(string section, string key) => Value(ini, section, key)?.Split(',')
                .Select(x => int.TryParse(x, out int n) ? n : 0).ToArray();
            byte[]? Asset(string section, string? file = null)
            {
                string? image = file ?? Value(ini, section, "ImageFile");
                var entry = zip.Entries.FirstOrDefault(e => Path.GetDirectoryName(ini.FullName) == Path.GetDirectoryName(e.FullName)
                    && e.Name.Equals(image, StringComparison.OrdinalIgnoreCase));
                if (entry == null || !entry.Name.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) return null;
                var bytes = Read(entry, 4000000);
                total += bytes.Length;
                if (total > 16000000) throw new InvalidDataException(UiText.Get("Za dużo danych w pakiecie."));
                using var check = Decode(bytes);
                return bytes;
            }
            var menu = Asset("Menu");
            int index = result.FindIndex(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                if (menu == null) continue;
                Add(name, [], null, null);
                index = result.Count - 1;
            }
            result[index] = result[index] with
            {
                Author = Value(ini, "general", "AuthorName"),
                TextColor = ColorValue(ini, "Button"),
                Menu = menu,
                Caption = Asset("Caption"),
                CaptionEdges = Margins("Caption", "SizingMargins"),
                CaptionColor = ColorValue(ini, "Caption"),
                MenuPadding = Margins("Menu", "ContentMargins"),
                TileMenu = Value(ini, "Menu", "ResizeType")?.EndsWith("tile", StringComparison.OrdinalIgnoreCase) == true,
                Arrow = Asset("MenuItemSubmenu", Value(ini, "MenuItemSubmenu", "Image1")?.Split(',')[0].Trim()),
                CloseIcon = Asset("Close", "z-close.png"),
                MenuText = ColorValue(ini, "MenuItem"),
                MenuEdges = Value(ini, "Menu", "SizingMargins")?.Split(',').Select(v => int.TryParse(v, out int n) ? n : 0).ToArray(),
                Button = Asset("Button"),
                ButtonStates = int.TryParse(Value(ini, "Button", "ImageCount"), out int count) ? count : 1
            };
        }
        if (result.Count == 0)
            throw new InvalidDataException(UiText.Get("W ZIP brakuje tła PNG opisanego przez tlbhost.xml, tlbskin.ini lub NetMonSkin.ini. Możesz wskazać wybraną grafikę PNG osobno."));
        return result;
    }
}


