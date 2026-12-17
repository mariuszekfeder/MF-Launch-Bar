using Microsoft.Win32;
public partial class Editor
{
    void SkinList(string label, string? value, Action<string?> set, string first = "Domyślna")
    {
        Choose(label, new[] { first }.Concat(b.Skins.Select(s => s.Name)).ToArray(), b.Skins.FindIndex(s => s.Name == value) + 1, i => set(i == 0 ? null : b.Skins[i - 1].Name));
    }
    void Skins()
    {
        SkinList("Skórka paska", b.ActiveSkin, v => { l.Switch(v); RefreshPage(); }, "Bez skórki graficznej");
        Toggle("Używaj grafiki skórki na pasku i we wszystkich menu", b.SkinBar, v => { b.SkinBar = v; RefreshPage(); });
        var s = l.Skin(b.ActiveSkin);
        if (s != null) Hint(s.Name + "   ·   " + (s.Author ?? "Autor nieznany") + (s.Top.Length == 0 ? "   ·   tylko menu" : ""));
        Actions(Btn("Importuj ZIP, PNG lub PDS…", ImportSkin), Btn("Biblioteka True Launch Bar ↗", () => Open("https://www.truelaunchbar.com/skinslib/")),
            Btn("Wyłącz", () => { l.Switch(null); RefreshPage(); }));
        if (s != null) Actions(Btn("Usuń z paska…", () =>
        {
            if (!Confirm("Usunąć skórkę " + s.Name + " z tego paska?")) return;
            l.Switch(null); b.Skins.Remove(s); l.Looks.Remove(s.Name); b.Appearances.Remove(s.Name);
            foreach (var m in l.Modules.Values) if (m.Skin == s.Name) m.Skin = null;
            RefreshPage();
        }));
        TitleRow("Menu i podmenu");
        Hint("Każdy poziom menu korzysta ze skórki paska. Jeśli brakuje grafiki menu, program używa tła paska.");
        Toggle("Pionowe nagłówki folderów", l.MenuCaptions, v => { l.MenuCaptions = v; RefreshPage(); });
        Actions(Btn("Wczytaj czcionki, nagłówki i rozmiar ikon z True Launch Bar", () => { TlbImport.ApplyMenu(l); RefreshPage(); }));
        Hint("Rozwiń folder, wskazując go myszą. Środkowy przycisk otwiera folder w Eksploratorze. Esc zamyka bieżący poziom.");
        using var renderer = new Strip(l, true, menuOnly: true);
        var example = renderer.MenuFrame("Narzędzia");
        var menuPreview = new StackPanel { Margin = renderer.MenuInsets("Narzędzia"), MinWidth = 180 };
        foreach (string name in new[] { "Dokumenty", "Muzyka", "Programy" })
            menuPreview.Children.Add(new TextBlock
            {
                Text = name,
                FontFamily = new FontFamily(l.MenuFont),
                FontSize = l.MenuPoints * 4 / 3,
                Foreground = Paint(MenuInk(l)),
                Margin = new Thickness(9, 6, 9, 6)
            });
        example.Children.Add(menuPreview);
        example.HorizontalAlignment = HorizontalAlignment.Left;
        Body.Children.Add(new Expander { Header = "Podgląd menu", Content = example });
        TitleRow("Edytor skórki");
        ColorBox("Tło bez obrazu", l.Background ?? Surfaces[Math.Clamp(b.Theme, 0, 4)], v => l.Background = v);
        ColorBox("Tekst", Ink(l), v => l.Ink = v);
        ColorBox("Zegar", b.Accent, v => b.Accent = v);
        Actions(Btn("Zapisz skórkę jako…", () =>
        {
            string? path = SaveAs("Skórki", "Skórka paska|*.pds", "Motyw.pds"); if (path == null) return;
            var name = Path.GetFileNameWithoutExtension(path);
            var image = (s ?? new BarSkin(name, [], null, null)) with { Name = name };
            var copy = Profile.Clone(l); copy.Switch(Guid.NewGuid().ToString());
            string prev = b.ActiveSkin ?? "";
            var pack = new SkinPack(image, copy.Looks[prev], copy.Bar.Appearances[prev]);
            File.WriteAllText(path, JsonSerializer.Serialize(pack));
            Install(pack); RefreshPage();
        }));
        Hint("PDS zapisuje grafikę, kolory, czcionki, wskaźniki i przezroczystość. Zaokrąglenie oraz gradient ustawisz w sekcji Wygląd.");
    }
    void Install(SkinPack pack)
    {
        Profile.CheckSkin(pack.Skin);
        string name = pack.Skin.Name;
        if (string.IsNullOrWhiteSpace(name) || pack.Style == null || pack.Colors == null) throw new IOException("Nieprawidłowa skórka.");
        if (b.ActiveSkin == name) l.Switch(null);
        b.Skins.RemoveAll(x => x.Name == name); b.Skins.Add(pack.Skin);
        l.Looks[name] = pack.Colors; b.Appearances[name] = pack.Style; l.Switch(name);
    }
    void ImportSkin()
    {
        var d = new OpenFileDialog { InitialDirectory = Path.Combine(Program.Home, "Skórki"), Filter = "Skórki i obrazy|*.zip;*.png;*.pds" };
        if (d.ShowDialog(this) != true) return;
        if (Path.GetExtension(d.FileName).Equals(".pds", StringComparison.OrdinalIgnoreCase))
        {
            Install(JsonSerializer.Deserialize<SkinPack>(File.ReadAllText(d.FileName)) ?? throw new IOException("Niepoprawny plik."));
        }
        else
        {
            var skins = BarSkin.Import(d.FileName);
            foreach (var s in skins) { b.Skins.RemoveAll(x => x.Name == s.Name); b.Skins.Add(s); }
            l.Switch(skins.First().Name); b.SkinBar = b.SkinMenu = true;
        }
        RefreshPage();
    }
    internal static int ModuleSection(string id) => id switch
    {
        "Zegar" => 5,
        "Dyski" => 6,
        "Grupy" or "Skróty" or "Miejsca" => 4,
        _ => 3
    };
    const string NstNotes =
        "NetSpeedTray musi być uruchomiony. Możesz go wyświetlić na jednym pasku MF naraz.\n\n" +
        "Gdy pasek się schowa lub zabraknie miejsca, panel NST może chwilowo wrócić na pasek zadań. " +
        "Po rozwinięciu paska lub zmianie jego położenia wykresy mogą pojawić się z niewielkim opóźnieniem.";

    static void AddNstInfo(Expander box)
    {
        var title = new StackPanel { Orientation = Orientation.Horizontal };
        title.Children.Add(new TextBlock { Text = box.Header.ToString(), VerticalAlignment = VerticalAlignment.Center });
        title.Children.Add(new Border
        {
            Background = Paint(0xDBF4F1), CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9, 2, 9, 2), Margin = new Thickness(10, 0, 0, 0),
            Child = new TextBlock { Text = "Opcja  ⓘ", FontWeight = FontWeights.SemiBold, Foreground = Paint(0x006A63) }
        });
        title.ToolTip = new ToolTip
        {
            Padding = new Thickness(12, 9, 12, 9),
            Content = new TextBlock { Text = NstNotes, MaxWidth = 340, TextWrapping = TextWrapping.Wrap, FontSize = 13 }
        };
        ToolTipService.SetInitialShowDelay(title, 250);
        ToolTipService.SetShowDuration(title, 30000);
        System.Windows.Automation.AutomationProperties.SetName(box, "NetSpeedTray · opcja");
        System.Windows.Automation.AutomationProperties.SetHelpText(box, NstNotes);
        box.Header = title;
    }

    void Plugins()
    {
        Hint("Zaznacz elementy widoczne na pasku. Strzałki zmieniają ich kolejność. Rozwiń nazwę, aby dostosować ustawienia.");
        foreach (string id in l.Order)
        {
            bool dll = Program.Types.ContainsKey(id);
            if (!dll && id is not ("Miejsca" or "Grupy" or "Skróty")) continue;
            var plugin = dll ? Program.Plugin(id) : null;
            var o = l.Opt(id); int n = l.Order.IndexOf(id);
            void Move(int offset)
            {
                int j = Math.Clamp(n + offset, 0, l.Order.Count - 1); l.Order.RemoveAt(n); l.Order.Insert(j, id); l.ItemOrder.Clear(); RefreshPage();
            }
            var header = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
            var arrows = new StackPanel { Orientation = Orientation.Horizontal };
            arrows.Children.Add(Btn("↑", () => Move(-1))); arrows.Children.Add(Btn("↓", () => Move(1)));
            DockPanel.SetDock(arrows, Dock.Right); header.Children.Add(arrows);
            var on = new CheckBox { IsChecked = o.Enabled, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            on.Click += (_, _) => { o.Enabled = on.IsChecked == true; if(id=="NetSpeedTray" && o.Enabled) foreach(var other in draft.Bars.Where(x=>x!=l)) other.Opt(id).Enabled=false; Changed(); }; header.Children.Add(on);
            var box = new Expander { Header = plugin?.Name ?? id, VerticalAlignment = VerticalAlignment.Center };
            if (id == "NetSpeedTray") AddNstInfo(box);
            header.Children.Add(box); Body.Children.Add(header);
            int start = Body.Children.Count;
            if (dll)
            {
                if (id is not ("Grupy" or "Skróty" or "Zasilanie" or "Dzwiek" or "NetSpeedTray")) Range("Odświeżanie (s)", o.Interval, 1, 60, v => o.Interval = v);
                SkinList("Tło modułu", o.Skin, v => o.Skin = v, "Przezroczyste");
                foreach (var f in plugin!.Fields)
                {
                    if (f.Min != f.Max) Range(f.Label, o.Num(f.Key, int.Parse(f.Default)), f.Min, f.Max, v => o.Values[f.Key] = v.ToString());
                    else if (bool.TryParse(f.Default, out bool flag)) Toggle(f.Label, o.Flag(f.Key, flag), v => o.Values[f.Key] = v.ToString());
                    else TextField(f.Label, o.Get(f.Key, f.Default), v => o.Values[f.Key] = v);
                }
            }
            int target = ModuleSection(id);
            if (id == "NetSpeedTray")
            {
                Hint(NstNotes.Replace("\n\n", "\n"));
                Hint("Kliknij oryginalny panel prawym przyciskiem myszy, aby otworzyć menu NST. W widoku pionowym najpierw kliknij ułożone jeden pod drugim wykresy, aby pokazać oryginalny panel.");
            }
            else Actions(Btn("Więcej ustawień…", () => { if (target == 4) group = id == "Miejsca" ? -2 : -1; Nav.SelectedIndex = target == 3 ? 0 : target; }));
            var content = new StackPanel { Margin = new Thickness(0, 8, 0, 10) };
            while (Body.Children.Count > start) { var item = Body.Children[start]; Body.Children.RemoveAt(start); content.Children.Add(item); }
            box.Content = content;
        }
        Actions(Btn("Folder wtyczek", () => Open(Path.Combine(AppContext.BaseDirectory, "Wtyczki"))));
        Hint("Instaluj tylko zaufane biblioteki zgodne z Pasek.SDK. Program ładuje je przy starcie.");
    }
    void Fonts(string current, float points, System.Drawing.FontStyle style, Action<string, float, System.Drawing.FontStyle> set)
    {
        Actions(Btn($"{current}   ·   {points} pt   ·   Zmień czcionkę…", () =>
        {
            using var font = new System.Drawing.Font(current, points, style);
            using var dialog = new Forms.FontDialog { Font = font, MinSize = 6, MaxSize = 56 };
            if (dialog.ShowDialog() == Forms.DialogResult.OK) { set(dialog.Font.Name, dialog.Font.Size, dialog.Font.Style); RefreshPage(); }
        }));
    }
    void Clock()
    {
        var o = l.Opt("Zegar"); var c = b.Clock;
        Toggle("Pokaż zegar", o.Enabled, v => o.Enabled = v);
        Toggle("Sekundy przy domyślnym formacie", b.Seconds, v => b.Seconds = v);
        Toggle("Data pod godziną", c.Date, v => c.Date = v);
        Toggle("Wyśrodkuj", c.Center, v => c.Center = v);
        TextField("Nazwa", c.Name, v => c.Name = v);
        TextField("Format (np. HH:mm:ss)", c.Format, v => c.Format = v);
        var zones = TimeZoneInfo.GetSystemTimeZones().ToList();
        Choose("Strefa czasowa", new[] { "Lokalna" }.Concat(zones.Select(z => z.DisplayName)).ToArray(), zones.FindIndex(z => z.Id == c.Zone) + 1, i => c.Zone = i == 0 ? null : zones[i - 1].Id);
        Fonts(c.FontName, c.Points, c.Style, (n, p, s) => (c.FontName, c.Points, c.Style) = (n, p, s));
        ColorBox("Cyfry zegara", b.Accent, v => b.Accent = v);
        TitleRow("Alarm codzienny");
        TextField("Lokalnie (HH:mm)", o.Get("alarm"), v => o.Values["alarm"] = v);
        TextField("Komunikat", o.Get("message", "Pora na przerwę"), v => o.Values["message"] = v);
    }
    void Disks()
    {
        var o = l.Opt("Dyski"); var d = b.Disks;
        Toggle("Pokaż dyski", o.Enabled, v => o.Enabled = v);
        Range("Liczba rzędów", d.Rows, 1, 10, v => d.Rows = v);
        Range("Wysokość wiersza", d.Height, 16, 64, v => d.Height = v);
        Choose("Wskaźnik", ["Bez wykresu", "Pionowy", "Poziomy"], d.Graph, v => d.Graph = v);
        Toggle("Litera napędu", d.Letter, v => d.Letter = v);
        Range("Odstęp po literze (px)", d.LetterGap, 0, 24, v => d.LetterGap = v);
        Toggle("Wolne miejsce", d.Free, v => d.Free = v);
        Toggle("Całkowita pojemność", d.Total, v => d.Total = v); Toggle("Procent wolnego miejsca", d.Percent, v => d.Percent = v);
        Toggle("Odczyt i zapis (MB/s)", o.Flag("io"), v => o.Values["io"] = v.ToString());
        Fonts(d.FontName, d.Points, d.Style, (n, p, s) => (d.FontName, d.Points, d.Style) = (n, p, s));
        ColorBox("Wolne", d.FreeColor ?? 0x8EE79C, v => d.FreeColor = v);
        ColorBox("Zajęte", d.UsedColor ?? 0x52667A, v => d.UsedColor = v);
        ColorBox("Alarm", d.AlarmColor, v => d.AlarmColor = v);
        TitleRow("Napędy");
        Toggle("Dyski wymienne", d.Removable, v => d.Removable = v);
        Toggle("Tylko napędy z regułą", d.OnlyListed, v => d.OnlyListed = v);
        Range("Domyślny alarm (%)", d.Threshold, 0, 100, v => d.Threshold = v);
        foreach (var root in DriveSpace.Read().Select(x => x.Root).Union(d.Rules.Keys).Order())
        {
            var rule = d.Rules.GetValueOrDefault(root) ?? new DriveRule();
            Toggle("Ukryj " + root, rule.Hidden, v => d.Rules[root] = rule = rule with { Hidden = v });
            Range(root + "   Alarm (%)", rule.Threshold ?? d.Threshold, 0, 100, v => d.Rules[root] = rule = rule with { Threshold = v });
            if (d.Rules.ContainsKey(root)) Actions(Btn("Usuń regułę", () => { d.Rules.Remove(root); RefreshPage(); }));
            else Actions(Btn("Dodaj regułę", () => { d.Rules[root] = rule; RefreshPage(); }));
        }
    }
    string? SaveAs(string folder, string filter, string name)
    {
        var d = new SaveFileDialog { Filter = filter, FileName = name, InitialDirectory = Path.Combine(Program.Home, folder) };
        return d.ShowDialog(this) == true ? d.FileName : null;
    }
}


