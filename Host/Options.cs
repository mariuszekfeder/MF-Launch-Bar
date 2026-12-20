using Microsoft.Win32;
public partial class Editor
{
    void SkinList(string label, string? value, Action<string?> set, string? first = null)
    {
        Choose(label, new[] { first ?? UiText.Get("Domyślna") }.Concat(b.Skins.Select(s => s.Name)).ToArray(), b.Skins.FindIndex(s => s.Name == value) + 1, i => set(i == 0 ? null : b.Skins[i - 1].Name));
    }
    void Skins()
    {
        SkinList(UiText.Get("Skórka paska"), b.ActiveSkin, v => { l.Switch(v); RefreshPage(); }, UiText.Get("Bez skórki graficznej"));
        Toggle(UiText.Get("Używaj grafiki skórki na pasku i we wszystkich menu"), b.SkinBar, v => { b.SkinBar = v; RefreshPage(); });
        var s = l.Skin(b.ActiveSkin);
        if (s != null) Hint(s.Name + "   ·   " + (s.Author ?? UiText.Get("Autor nieznany")) + (s.Top.Length == 0 ? UiText.Get("   ·   tylko menu") : ""));
        Actions(Btn(UiText.Get("Importuj ZIP, PNG lub PDS…"), ImportSkin), Btn(UiText.Get("Biblioteka True Launch Bar ↗"), () => Open("https://www.truelaunchbar.com/skinslib/")),
            Btn(UiText.Get("Wyłącz"), () => { l.Switch(null); RefreshPage(); }));
        if (s != null) Actions(Btn(UiText.Get("Usuń z paska…"), () =>
        {
            if (!Confirm(UiText.Get("Usunąć skórkę ") + s.Name + UiText.Get(" z tego paska?"))) return;
            l.Switch(null); b.Skins.Remove(s); l.Looks.Remove(s.Name); b.Appearances.Remove(s.Name);
            foreach (var m in l.Modules.Values) if (m.Skin == s.Name) m.Skin = null;
            RefreshPage();
        }));
        TitleRow(UiText.Get("Menu i podmenu"));
        Hint(UiText.Get("Każdy poziom menu korzysta ze skórki paska. Jeśli brakuje grafiki menu, program używa tła paska."));
        Toggle(UiText.Get("Pionowe nagłówki folderów"), l.MenuCaptions, v => { l.MenuCaptions = v; RefreshPage(); });
        Actions(Btn(UiText.Get("Wczytaj czcionki, nagłówki i rozmiar ikon z True Launch Bar"), () => { TlbImport.ApplyMenu(l); RefreshPage(); }));
        Hint(UiText.Get("Rozwiń folder, wskazując go myszą. Środkowy przycisk otwiera folder w Eksploratorze. Esc zamyka bieżący poziom."));
        using var renderer = new Strip(l, true, menuOnly: true);
        var example = renderer.MenuFrame(UiText.Get("Narzędzia"));
        var menuPreview = new StackPanel { Margin = renderer.MenuInsets(UiText.Get("Narzędzia")), MinWidth = 180 };
        foreach (string name in new[] { UiText.Get("Dokumenty"), UiText.Get("Muzyka"), UiText.Get("Programy") })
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
        Body.Children.Add(new Expander { Header = UiText.Get("Podgląd menu"), Content = example });
        TitleRow(UiText.Get("Edytor skórki"));
        ColorBox(UiText.Get("Tło bez obrazu"), l.Background ?? Surfaces[Math.Clamp(b.Theme, 0, 4)], v => l.Background = v);
        ColorBox(UiText.Get("Tekst"), Ink(l), v => l.Ink = v);
        ColorBox("Zegar", b.Accent, v => b.Accent = v);
        Actions(Btn(UiText.Get("Zapisz skórkę jako…"), () =>
        {
            string? path = SaveAs("Skórki", UiText.Get("Skórka paska|*.pds"), "Motyw.pds"); if (path == null) return;
            var name = Path.GetFileNameWithoutExtension(path);
            var image = (s ?? new BarSkin(name, [], null, null)) with { Name = name };
            var copy = Profile.Clone(l); copy.Switch(Guid.NewGuid().ToString());
            string prev = b.ActiveSkin ?? "";
            var pack = new SkinPack(image, copy.Looks[prev], copy.Bar.Appearances[prev]);
            File.WriteAllText(path, JsonSerializer.Serialize(pack));
            Install(pack); RefreshPage();
        }));
        Hint(UiText.Get("PDS zapisuje grafikę, kolory, czcionki, wskaźniki i przezroczystość. Zaokrąglenie oraz gradient ustawisz w sekcji Wygląd."));
    }
    void Install(SkinPack pack)
    {
        Profile.CheckSkin(pack.Skin);
        string name = pack.Skin.Name;
        if (string.IsNullOrWhiteSpace(name) || pack.Style == null || pack.Colors == null) throw new IOException(UiText.Get("Nieprawidłowa skórka."));
        if (b.ActiveSkin == name) l.Switch(null);
        b.Skins.RemoveAll(x => x.Name == name); b.Skins.Add(pack.Skin);
        l.Looks[name] = pack.Colors; b.Appearances[name] = pack.Style; l.Switch(name);
    }
    void ImportSkin()
    {
        var d = new OpenFileDialog { InitialDirectory = Path.Combine(Program.Home, "Skórki"), Filter = UiText.Get("Skórki i obrazy|*.zip;*.png;*.pds") };
        if (d.ShowDialog(this) != true) return;
        if (Path.GetExtension(d.FileName).Equals(".pds", StringComparison.OrdinalIgnoreCase))
        {
            Install(JsonSerializer.Deserialize<SkinPack>(File.ReadAllText(d.FileName)) ?? throw new IOException(UiText.Get("Niepoprawny plik.")));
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
        "NetSpeedTray" => 18,
        "Muzyka" => 19,
        "Grupy" or "Skróty" or "Miejsca" => 4,
        _ => 3
    };
    static string NstNotes =>
        UiText.Get("NetSpeedTray musi być uruchomiony. Możesz go wyświetlić na jednym pasku MF naraz.\n\n") +
        UiText.Get("Gdy pasek się schowa lub zabraknie miejsca, panel NST może chwilowo wrócić na pasek zadań. ") +
        UiText.Get("Po rozwinięciu paska lub zmianie jego położenia wykresy mogą pojawić się z niewielkim opóźnieniem.");

    static void AddNstInfo(Expander box)
    {
        var title = new StackPanel { Orientation = Orientation.Horizontal };
        title.Children.Add(new TextBlock { Text = box.Header.ToString(), VerticalAlignment = VerticalAlignment.Center });
        title.Children.Add(new Border
        {
            Background = Paint(0xDBF4F1), CornerRadius = new CornerRadius(10),
            Padding = new Thickness(9, 2, 9, 2), Margin = new Thickness(10, 0, 0, 0),
            Child = new TextBlock { Text = UiText.Get("Opcja  ⓘ"), FontWeight = FontWeights.SemiBold, Foreground = Paint(0x006A63) }
        });
        title.ToolTip = new ToolTip
        {
            Padding = new Thickness(12, 9, 12, 9),
            Content = new TextBlock { Text = NstNotes, MaxWidth = 340, TextWrapping = TextWrapping.Wrap, FontSize = 13 }
        };
        ToolTipService.SetInitialShowDelay(title, 250);
        ToolTipService.SetShowDuration(title, 30000);
        System.Windows.Automation.AutomationProperties.SetName(box, UiText.Get("NetSpeedTray · opcja"));
        System.Windows.Automation.AutomationProperties.SetHelpText(box, NstNotes);
        box.Header = title;
    }

    void Plugins(string? only=null)
    {
        if(only==null)
        {
            if(Program.IncompatibleWidgets.Count>0)Hint(T("Nie udało się załadować wtyczek","Failed to load widgets")+" ("+LocalPrograms.ArchitectureName+") · "+string.Join(", ",Program.IncompatibleWidgets));
            TitleRow(T("Pulpit","Desktop"));
            Toggle(T("Menedżer otwartych okien","Open window manager"),l.Opt("WindowsList").Enabled,v=>l.Opt("WindowsList").Enabled=v);
            Toggle(T("Centrum narzędzi Windows","Windows tools"),l.Opt("WindowsTools").Enabled,v=>l.Opt("WindowsTools").Enabled=v);
            DesktopPage();var choices=new StackPanel();
            foreach(var (pl,en,cmd) in Strip.Tools)
            {
                var check=new CheckBox{Content=T(pl,en),IsChecked=!l.Menu.HiddenTools.Contains(cmd),Margin=new Thickness(10,4,0,4)};
                check.Click+=(_,_)=>{l.Menu.HiddenTools.Remove(cmd);if(check.IsChecked!=true)l.Menu.HiddenTools.Add(cmd);Changed();};
                choices.Children.Add(check);
            }
            Body.Children.Add(new Expander{Header=T("Wybierz narzędzia","Choose tools"),Content=choices});
        }
        Hint(UiText.Get("Zaznacz elementy widoczne na pasku. Strzałki zmieniają ich kolejność. Rozwiń nazwę, aby dostosować ustawienia."));
        foreach (string id in l.Order)
        {
            if(only!=null && id!=only)continue;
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
            var box = new Expander { Header = plugin?.Name ?? UiText.Get(id), VerticalAlignment = VerticalAlignment.Center };
            if (id == "NetSpeedTray") AddNstInfo(box);
            box.IsExpanded=only!=null;
            header.Children.Add(box); Body.Children.Add(header);
            int start = Body.Children.Count;
            if (dll)
            {
                if (id is not ("Grupy" or "Skróty" or "Zasilanie" or "Dzwiek" or "NetSpeedTray")) Range(UiText.Get("Odświeżanie (s)"), o.Interval, 1, 60, v => o.Interval = v);
                SkinList(UiText.Get("Tło modułu"), o.Skin, v => o.Skin = v, UiText.Get("Przezroczyste"));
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
                Hint(UiText.Get("Kliknij oryginalny panel prawym przyciskiem myszy, aby otworzyć menu NST. W widoku pionowym najpierw kliknij ułożone jeden pod drugim wykresy, aby pokazać oryginalny panel."));
            }
            else if(only==null) Actions(Btn(UiText.Get("Więcej ustawień…"), () => { if (target == 4) group = id == "Miejsca" ? -2 : -1; Navigate(target == 3 ? 0 : target); }));
            var content = new StackPanel { Margin = new Thickness(0, 8, 0, 10) };
            while (Body.Children.Count > start) { var item = Body.Children[start]; Body.Children.RemoveAt(start); content.Children.Add(item); }
            box.Content = content;
        }
        Actions(Btn(UiText.Get("Folder wtyczek"), () => Open(Path.Combine(AppContext.BaseDirectory, "Wtyczki"))));
        Hint(UiText.Get("Instaluj tylko zaufane biblioteki zgodne z Pasek.SDK. Program ładuje je przy starcie."));
    }
    void Fonts(string current, float points, System.Drawing.FontStyle style, Action<string, float, System.Drawing.FontStyle> set)
    {
        Actions(Btn(UiText.Format("{current}   ·   {points} pt   ·   Zmień czcionkę…", "{0}   ·   {1} pt   ·   Zmień czcionkę…", current, points), () =>
        {
            using var font = new System.Drawing.Font(current, points, style);
            using var dialog = new Forms.FontDialog { Font = font, MinSize = 6, MaxSize = 56 };
            if (dialog.ShowDialog() == Forms.DialogResult.OK) { set(dialog.Font.Name, dialog.Font.Size, dialog.Font.Style); RefreshPage(); }
        }));
    }
    void Clock()
    {
        var o = l.Opt("Zegar"); var c = b.Clock;
        Toggle(UiText.Get("Pokaż zegar"), o.Enabled, v => o.Enabled = v);
        Toggle(UiText.Get("Sekundy przy domyślnym formacie"), b.Seconds, v => b.Seconds = v);
        Toggle(UiText.Get("Data pod godziną"), c.Date, v => c.Date = v);
        Toggle(UiText.Get("Wyśrodkuj"), c.Center, v => c.Center = v);
        TextField(UiText.Get("Nazwa"), c.Name, v => c.Name = v);
        TextField(UiText.Get("Format (np. HH:mm:ss)"), c.Format, v => c.Format = v);
        var zones = TimeZoneInfo.GetSystemTimeZones().ToList();
        Choose(UiText.Get("Strefa czasowa"), new[] { UiText.Get("Lokalna") }.Concat(zones.Select(z => z.DisplayName)).ToArray(), zones.FindIndex(z => z.Id == c.Zone) + 1, i => c.Zone = i == 0 ? null : zones[i - 1].Id);
        Fonts(c.FontName, c.Points, c.Style, (n, p, s) => (c.FontName, c.Points, c.Style) = (n, p, s));
        ColorBox(UiText.Get("Cyfry zegara"), b.Accent, v => b.Accent = v);
        TitleRow(UiText.Get("Alarm codzienny"));
        TextField(UiText.Get("Lokalnie (HH:mm)"), o.Get("alarm"), v => o.Values["alarm"] = v);
        TextField(UiText.Get("Komunikat"), o.Get("message", UiText.Get("Pora na przerwę")), v => o.Values["message"] = v);
    }
    void Disks()
    {
        var o = l.Opt("Dyski"); var d = b.Disks;
        Toggle(UiText.Get("Pokaż dyski"), o.Enabled, v => o.Enabled = v);
        Toggle(T("Menu dysku pod prawym przyciskiem","Drive menu on right-click"),l.Menu.DriveMenu,v=>l.Menu.DriveMenu=v);
        Toggle(T("Otwieraj menu dysku po najechaniu","Open drive menu on hover"),l.Menu.DriveHover,v=>l.Menu.DriveHover=v);
        Hint(T("Lewy przycisk otwiera dysk. Opóźnienie ustaw w sekcji Mysz i przeciąganie.","Left-click opens the drive. Set the hover delay under Mouse and dragging."));
        Range(UiText.Get("Liczba rzędów"), d.Rows, 1, 10, v => d.Rows = v);
        Range(UiText.Get("Wysokość wiersza"), d.Height, 16, 64, v => d.Height = v);
        Choose(UiText.Get("Wskaźnik"), [UiText.Get("Bez wykresu"), UiText.Get("Pionowy"), UiText.Get("Poziomy")], d.Graph, v => d.Graph = v);
        Toggle(UiText.Get("Litera napędu"), d.Letter, v => d.Letter = v);
        Range(UiText.Get("Odstęp po literze (px)"), d.LetterGap, 0, 24, v => d.LetterGap = v);
        Toggle(UiText.Get("Wolne miejsce"), d.Free, v => d.Free = v);
        Toggle(UiText.Get("Całkowita pojemność"), d.Total, v => d.Total = v); Toggle(UiText.Get("Procent wolnego miejsca"), d.Percent, v => d.Percent = v);
        Toggle(UiText.Get("Odczyt i zapis (MB/s)"), o.Flag("io"), v => o.Values["io"] = v.ToString());
        Fonts(d.FontName, d.Points, d.Style, (n, p, s) => (d.FontName, d.Points, d.Style) = (n, p, s));
        ColorBox(UiText.Get("Wolne"), d.FreeColor ?? 0x8EE79C, v => d.FreeColor = v);
        ColorBox(UiText.Get("Zajęte"), d.UsedColor ?? 0x52667A, v => d.UsedColor = v);
        ColorBox("Alarm", d.AlarmColor, v => d.AlarmColor = v);
        TitleRow(UiText.Get("Napędy"));
        Toggle(UiText.Get("Dyski wymienne"), d.Removable, v => d.Removable = v);
        Toggle(UiText.Get("Tylko napędy z regułą"), d.OnlyListed, v => d.OnlyListed = v);
        Range(UiText.Get("Domyślny alarm (%)"), d.Threshold, 0, 100, v => d.Threshold = v);
        foreach (var root in DriveSpace.Read().Select(x => x.Root).Union(d.Rules.Keys).Order())
        {
            var rule = d.Rules.GetValueOrDefault(root) ?? new DriveRule();
            Toggle(UiText.Get("Ukryj ") + root, rule.Hidden, v => d.Rules[root] = rule = rule with { Hidden = v });
            Range(root + "   Alarm (%)", rule.Threshold ?? d.Threshold, 0, 100, v => d.Rules[root] = rule = rule with { Threshold = v });
            if (d.Rules.ContainsKey(root)) Actions(Btn(UiText.Get("Usuń regułę"), () => { d.Rules.Remove(root); RefreshPage(); }));
            else Actions(Btn(UiText.Get("Dodaj regułę"), () => { d.Rules[root] = rule; RefreshPage(); }));
        }
    }
    string? SaveAs(string folder, string filter, string name)
    {
        var d = new SaveFileDialog { Filter = filter, FileName = name, InitialDirectory = Path.Combine(Program.Home, folder) };
        return d.ShowDialog(this) == true ? d.FileName : null;
    }
}


