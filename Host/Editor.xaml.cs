using Microsoft.Win32;
public partial class Editor : Window
{
    Profile draft;
    int index, group = -1;
    Layout l => draft.Bars[index];
    Settings b => l.Bar;
    Strip? sample;
    readonly DispatcherTimer delay = new() { Interval = TimeSpan.FromMilliseconds(240) };
    readonly string[] pages = [UiText.Get("Wygląd"), UiText.Get("Paski i położenie"), UiText.Get("Skórki"), UiText.Get("Wtyczki"), UiText.Get("Skróty i grupy"), UiText.Get("Zegar"), UiText.Get("Dyski"), UiText.Get("Profile i kopie zapasowe"), Get("Ogólne"),
        Get("Menu i podmenu"),T("Menu kontekstowe","Context menu"),T("Konserwacja skrótów","Shortcut maintenance"),
        T("Mysz i przeciąganie","Mouse and dragging"),T("Podpowiedzi","Tooltips"),T("Zabezpieczenia","Security"),
        T("O programie","About"),T("Foldery wirtualne","Virtual folders"),T("Ikony i przyciski","Icons and buttons"),
        "NetSpeedTray",T("Muzyka","Music")];
    static readonly int[] navigation=[8,1,0,2,9,10,4,17,16,11,12,13,3,5,6,18,19,14,7,15];
    internal void Navigate(int page)=>Nav.SelectedIndex=Array.IndexOf(navigation,page);
    public Editor(Profile profile, int current, int section, int selection = -1)
    {
        group = selection;
        InitializeComponent();
        Title = UiText.Get(Title);
        VersionLabel.Text = UiText.Get(VersionLabel.Text);
        ExitApp.Content = UiText.Get((string)ExitApp.Content);
        Cancel.Content = UiText.Get((string)Cancel.Content);
        Apply.Content = UiText.Get((string)Apply.Content);
        draft = profile; index = current;
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 20);
        foreach(int i in navigation)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin=new Thickness(i is 10 or 17 or 16 or 11 or 5 or 6 or 18 or 19?12:0,0,0,0) };
            row.Children.Add(new TextBlock { FontFamily = new FontFamily("Segoe MDL2 Assets"), Text = new[] { "\uE771", "\uE7F4", "\uE790", "\uE74C", "\uE8B7", "\uE917", "\uEDA2", "\uE74E", "\uE713","\uE700","\uE712","\uE90F","\uE962","\uE946","\uE72E","\uE946","\uE8B7","\uECA5","\uE968","\uE8D6" }[i], Width = 27, VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = pages[i], MaxWidth=141, TextWrapping=TextWrapping.Wrap, Foreground = Brushes.White }); Nav.Items.Add(row);
        }
        Navigate(section); Sync();
        Selector.SelectionChanged += (_, e) => { if (Selector.SelectedIndex >= 0 && Selector.SelectedIndex != index) { index = Selector.SelectedIndex; group = -1; Page(); } };
        Nav.SelectionChanged += (_, _) => { Nav.ScrollIntoView(Nav.SelectedItem); Page(); };
        Cancel.Click += (_, _) => Close(); ExitApp.Click += (_, _) => Program.Quit();
        Apply.Click += (_, _) => Safe(() => { SaveEditor(); });
        OK.Click += (_, _) => Safe(() => { if(SaveEditor()) Close(); });
        delay.Tick += (_, _) => Preview();
        Closed += (_, _) => { scanning?.Cancel(); delay.Stop(); sample?.Dispose(); };
        Page();
    }
    void Sync() { Selector.ItemsSource = draft.Bars.Select(x => x.Name).ToArray(); Selector.SelectedIndex = index; }
    void Changed()
    {
        saveBranch?.Invoke();
        Status.Text = UiText.Get("Podgląd  ·  zmiany niezapisane"); delay.Stop(); delay.Start();
    }
    int previewAxis=-1;
    void Preview()
    {
        delay.Stop();
        Safe(() => {
            var snapshot=Profile.Clone(l);
            if(sample!=null && previewAxis==l.Edge%2){sample.Update(snapshot);return;}
            var next=new Strip(snapshot,true);
            Sample.Child=next.View;sample?.Dispose();sample=next;previewAxis=l.Edge%2;
        });
    }
    internal void Page(bool keep = false)
    {
        scanning?.Cancel(); scanning?.Dispose(); scanning=null;
        saveBranch=null;
        double y = keep ? Scroll.VerticalOffset : 0;
        Program.Init(l);
        Body.Children.Clear(); int page=navigation[Nav.SelectedIndex]; Heading.Text = pages[page];
        switch (page)
        {
            case 0: Appearance(); break;
            case 1: Placement(); break;
            case 2: Skins(); break;
            case 3: Plugins(); break;
            case 4: Links(); break;
            case 5: Clock(); break;
            case 6: Disks(); break;
            case 7: Profiles(); break;
            case 8:
                Choose(UiText.Get("Język"), [UiText.Get("Język systemu"), "Polski", "English"],
                    draft.InterfaceLanguage switch { "pl" => 1, "en" => 2, _ => 0 },
                    choice => draft.InterfaceLanguage = choice == 1 ? "pl" : choice == 2 ? "en" : null);
                Hint(UiText.Get("Zapisz ustawienia i uruchom ponownie MF Launch Bar, aby zmienić język."));
                UpdatePage();
                Integrations();
                Toggle(Get("Ctrl + Alt + P otwiera ustawienia"), draft.Hotkey, v => draft.Hotkey = v);
                break;
            case 9: MenuPage();break;
            case 10: CommandPage();break;
            case 11: Maintenance();break;
            case 12: MousePage();break;
            case 13: TipPage();break;
            case 14: LockPage();break;
            case 16: VirtualPage();break;
            case 17: IconsPage();break;
            case 18: Plugins("NetSpeedTray");break;
            case 19: Plugins("Muzyka");break;
            case 15:
                TitleRow(T("O programie","About")+" · MF Launch Bar 2.6.5");
                Hint(LocalPrograms.SystemInfo);
                Hint(UiText.Get("Przygotowali Mariusz MF i ChatGPT (Astra 6.3) · Codex"));

                TitleRow(UiText.Get("Obsługa"));


                Hint(UiText.Get("Kliknij ☰ lub ikonę w zasobniku, aby otworzyć to okno. Przeciągnij plik na pasek, aby go przypiąć. Przeciągaj ikony i moduły, aby zmienić ich kolejność."));
                TitleRow(UiText.Get("Tryb przenośny"));
                Hint(Program.Home);
                Actions(Btn(T("Diagnostyka wtyczek…","Widget diagnostics…"),WidgetStats.Show));
                Actions(Btn(UiText.Get("Katalog programu"), () => Open(Program.Home)), Btn(UiText.Get("Dziennik błędów"), () => Open(Path.Combine(Program.Home, "Logi"))));
                break;
        }
        Scroll.ScrollToVerticalOffset(y); Preview();
    }
    void RefreshPage() { Changed(); Page(true); }
    void TitleRow(string s) => Body.Children.Add(new TextBlock { Text = s, FontWeight = FontWeights.SemiBold, FontSize = 16, Foreground = Paint(0x006A63), Margin = new Thickness(0, 10, 0, 8) });
    void Hint(string s) => Body.Children.Add(new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, Foreground = Paint(0x51677C), Margin = new Thickness(0, 4, 0, 10) });
    void Actions(params UIElement[] items) { var w = new WrapPanel { Margin = new Thickness(0, 5, 0, 2) }; foreach (var i in items) w.Children.Add(i); Body.Children.Add(w); }
    void Row(string label, UIElement control)
    {
        var line = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
        line.Children.Add(new TextBlock { Text = label, Width = 218, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        line.Children.Add(control); Body.Children.Add(line);
    }
    void Toggle(string name, bool value, Action<bool> set)
    {
        var check = new CheckBox { Content = name, IsChecked = value, Margin = new Thickness(0, 6, 0, 6), VerticalContentAlignment = VerticalAlignment.Center };
        check.Click += (_, _) => { set(check.IsChecked == true); Changed(); }; Body.Children.Add(check);
    }
    void TextField(string label, string? val, Action<string> set)
    {
        var box = new TextBox { Text = val ?? "", Padding = new Thickness(6, 4, 6, 4), BorderBrush = Paint(0xCAD7E2) };
        box.TextChanged += (_, _) => { set(box.Text); Changed(); }; Row(label, box);
    }
    void Range(string label, int val, int min, int max, Action<int> set, FrameworkElement? preview = null)
    {
        var line = new DockPanel(); var n = new TextBlock { Text = val.ToString(), Width = 48, TextAlignment = TextAlignment.Right };
        if (preview != null)
        {
            DockPanel.SetDock(preview, Dock.Right);
            line.Children.Add(preview);
        }
        DockPanel.SetDock(n, Dock.Right); line.Children.Add(n);
        var slider = new Slider { Minimum = min, Maximum = max, TickFrequency = 1, IsSnapToTickEnabled = true, Value = Math.Clamp(val, min, max), IsMoveToPointEnabled = true };
        slider.ValueChanged += (_, _) => { n.Text = ((int)slider.Value).ToString(); set((int)slider.Value); Changed(); };
        line.Children.Add(slider); Row(label, line);
    }
    void Choose(string label, string[] names, int val, Action<int> set)
    {
        var box = new ComboBox { ItemsSource = names, SelectedIndex = Math.Clamp(val, 0, names.Length - 1), Padding = new Thickness(6, 4, 6, 4) };
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) { set(box.SelectedIndex); Changed(); } }; Row(label, box);
    }
    void ColorBox(string name, int rgb, Action<int> set)
    {
        var btn = Btn($"#{rgb & 0xffffff:X6}", () =>
        {
            using var d = new Forms.ColorDialog { Color = System.Drawing.Color.FromArgb(rgb | unchecked((int)0xff000000)), FullOpen = true };
            if (d.ShowDialog() == Forms.DialogResult.OK) { set(d.Color.ToArgb()); RefreshPage(); }
        });
        btn.Background = Paint(rgb); btn.Foreground = btn.Background is SolidColorBrush p && p.Color.G * 2 + p.Color.R + p.Color.B > 550 ? Brushes.Black : Brushes.White;
        Row(name, btn);
    }
    void Appearance()
    {
        TitleRow(UiText.Get("Paleta kolorów"));
        int target = 0;
        var targets = new WrapPanel();
        Body.Children.Add(targets);
        var skin = new CheckBox { Content = UiText.Get("Użyj obrazu skórki zamiast koloru tła"), IsChecked = b.SkinBar, Margin = new Thickness(0, 2, 0, 6) };
        var glass = new CheckBox { Content = UiText.Get("Szklany gradient i obrys"), IsChecked = l.Glass, Margin = new Thickness(0, 6, 0, 6) };
        int Current(int id) => id switch { 0 => l.Background ?? Surfaces[Math.Clamp(b.Theme, 0, 4)], 1 => Ink(l), _ => b.Accent };
        var swatches = new Border[3];
        var palette = new Palette(Current(0), rgb =>
        {
            switch (target)
            {
                case 0:
                    l.Background = rgb; b.SkinBar = false; skin.IsChecked = false;
                    l.Glass = false; glass.IsChecked = false; break;
                case 1: l.Ink = rgb; break;
                default: b.Accent = rgb | unchecked((int)0xff000000); break;
            }
            for (int j = 0; j < 3; j++) swatches[j].Background = Paint(Current(j));
            Changed();
        });
        foreach (int i in Enumerable.Range(0, 3))
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal };
            swatches[i] = new Border { Width = 21, Height = 19, CornerRadius = new CornerRadius(4), Background = Paint(Current(i)), BorderBrush = Paint(0xB6C7CC), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 7, 0) };
            line.Children.Add(swatches[i]); line.Children.Add(new TextBlock { Text = new[] { UiText.Get("Tło paska"), UiText.Get("Tekst"), UiText.Get("Zegar") }[i] });
            var option = new RadioButton { Content = line, GroupName = UiText.Get("Element"), IsChecked = i == 0, Margin = new Thickness(0, 4, 22, 10), VerticalContentAlignment = VerticalAlignment.Center };
            option.Checked += (_, _) => { target = i; palette.Set(Current(i)); }; targets.Children.Add(option);
        }
        Body.Children.Add(palette);
        if (l.Skin(b.ActiveSkin)?.Top.Length > 0)
        {
            Body.Children.Add(skin);
            skin.Click += (_, _) => { b.SkinBar = skin.IsChecked == true; swatches[1].Background = Paint(Ink(l)); palette.Set(Current(target)); Changed(); };
            Hint(UiText.Get("Wybór koloru tła wyłącza obraz i gradient. Możesz je ponownie zaznaczyć."));
        }
        Range(UiText.Get("Przezroczystość tła (%)"), 100 - b.OpacityPercent, 0, 100, v => b.OpacityPercent = 100 - v);
        Range(UiText.Get("Zaokrąglenie (px)"), b.Radius, 0, 60, v => b.Radius = v);
        Body.Children.Add(glass); glass.Click += (_, _) => { l.Glass = glass.IsChecked == true; Changed(); };
        Toggle(UiText.Get("Cień pod paskiem"), l.Shadow, v => l.Shadow = v);
        Toggle(UiText.Get("Animacja pojawiania się"), l.Animate, v => l.Animate = v);
        Actions(Btn(pages[17],()=>Navigate(17)),Btn(pages[9],()=>Navigate(9)));
    }
    void IconsPage()
    {
        Toggle(T("Uprość nazwy nowych skrótów","Simplify new shortcut names"),l.Menu.Clean,v=>l.Menu.Clean=v);
        TitleRow(UiText.Get("Ikony i nazwy"));
        Range(UiText.Get("Foldery i grupy (px)"), b.FolderIconSize, 16, 96, v => b.FolderIconSize = v);
        Range(UiText.Get("Programy i pliki (px)"), b.ProgramIconSize, 16, 96, v => b.ProgramIconSize = v);

        Range(UiText.Get("Ikony w menu (px)"), l.MenuSize, 16, 64, v => l.MenuSize = v);
        Toggle(UiText.Get("Pokaż strzałki na ikonach skrótów"), l.ShortcutArrows, v => l.ShortcutArrows = v);
        Toggle(UiText.Get("Podpisy przypiętych ikon"), b.ShowLabels, v => b.ShowLabels = v);
    }
    void Placement()
    {
        Actions(Btn(UiText.Get("+ Nowy pasek"), () => { int edge = (l.Edge + 2) % 4; index = draft.Bars.Count; group = -1; draft.Bars.Add(new Layout { Name = UiText.Get("Pasek ") + (index + 1), Edge = edge }); Sync(); RefreshPage(); }),
            Btn(UiText.Get("Usuń bieżący pasek"), () => { if (draft.Bars.Count > 1 && Confirm(UiText.Get("Usunąć ten pasek z profilu?"))) { draft.Bars.RemoveAt(index); index = 0; Sync(); RefreshPage(); } }));

        TextField(UiText.Get("Nazwa"), l.Name, v => { l.Name = v; Sync(); });
        var screens = Forms.Screen.AllScreens;
        Choose("Monitor", new[] { UiText.Get("Główny") }.Concat(screens.Select(s => $"{s.DeviceName}   {s.Bounds.Width} × {s.Bounds.Height}")).ToArray(),
            Array.FindIndex(screens, s => s.DeviceName == b.ScreenName) + 1, i => b.ScreenName = i == 0 ? null : screens[i - 1].DeviceName);
        Choose(UiText.Get("Krawędź"), [UiText.Get("Lewa"), UiText.Get("Górna"), UiText.Get("Prawa"), UiText.Get("Dolna")], l.Edge, v => { l.Edge = v; b.Bottom = v == 3; RefreshPage(); });
        Choose(UiText.Get("Wyrównanie"), [UiText.Get("Początek"), UiText.Get("Środek"), UiText.Get("Koniec")], b.Alignment, v => b.Alignment = v);
        if(l.Edge%2==0)
        {
            Range(UiText.Get("Szerokość boczna"),l.SideWidth,120,420,v=>l.SideWidth=v);
            Range(UiText.Get("Kolumny dysków"),l.SideColumns,1,3,v=>l.SideColumns=v);
            Range(UiText.Get("Długość boczna (0 = auto)"),l.SideLength,0,5000,v=>l.SideLength=v);
            Choose(UiText.Get("NetSpeedTray z boku"),[UiText.Get("Wykresy jeden pod drugim"),UiText.Get("Panel obok paska"),UiText.Get("Na pasku zadań")],l.SideNst,v=>l.SideNst=v);
        }
        else Range(UiText.Get("Minimalna długość (0 = auto)"), l.MinLength, 0, 16384, v => l.MinLength = v);
        Hint(UiText.Get("Przeciągnij koniec paska, aby go poszerzyć. Dwuklik przywraca rozmiar automatyczny."));
        Toggle(UiText.Get("Zawsze na wierzchu"), b.AlwaysOnTop, v => b.AlwaysOnTop = v);
        Toggle(UiText.Get("Rezerwuj miejsce dla paska"), b.ReserveSpace, v => b.ReserveSpace = v);
        Toggle(UiText.Get("Automatycznie ukrywaj"), b.AutoHide, v => b.AutoHide = v);
        Range(UiText.Get("Zwłoka ukrywania (ms)"), l.Delay, 400, 7000, v => l.Delay = v);
        HandleSettings();
        Range(UiText.Get("Rozwijanie przy przeciąganiu (ms)"), l.MenuHoverDelay, 100, 1800, v => l.MenuHoverDelay = v);
        Range(UiText.Get("Zmiana podmenu (ms)"), l.MenuSwitchDelay, 100, 3000, v => l.MenuSwitchDelay = v);
        Hint(UiText.Get("Rezerwacja dotyczy całej krawędzi i działa przy wyłączonym autoukrywaniu."));
    }
    void HandleSettings()
    {
        var strip=new Border{Background=Paint(l.TagColor)};
        bool vertical=l.Edge%2==0;
        void Resize(int size)
        {
            l.TagSize=size;
            if(vertical)strip.Width=size;else strip.Height=size;
        }
        Resize(Math.Clamp(l.TagSize,4,24));
        if(vertical)strip.HorizontalAlignment=l.Edge==0?HorizontalAlignment.Left:HorizontalAlignment.Right;
        else strip.VerticalAlignment=l.Edge==1?VerticalAlignment.Top:VerticalAlignment.Bottom;
        var sampleHandle = new Border
        {
            Width = 2 * 96 / 2.54, Height = 32, Margin = new Thickness(12,0,0,0),
            Background = Paint(0x152B40), Child = strip,
            ToolTip = UiText.Get("Podgląd uchwytu po ukryciu paska")
        };
        Range(UiText.Get("Grubość uchwytu (px)"),l.TagSize,4,24,Resize,sampleHandle);
        ColorBox(UiText.Get("Kolor uchwytu"),l.TagColor,v=>l.TagColor=v);
    }
    bool Confirm(string msg) => MessageBox.Show(this, msg, "MF Launch Bar", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}





