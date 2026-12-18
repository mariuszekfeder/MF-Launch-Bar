sealed partial class Strip
{
    internal void CheckDragHover(FolderGroup group,Action<UIElement> over,Action<int> wait,Action<bool,string> check)
    {
        var button=GroupButton(group);
        var host=new Window{Content=button,Width=150,Height=80,ShowActivated=false,ShowInTaskbar=false,Left=350,Top=180};
        try
        {
            host.Show();
            wait(80);
            // Simulate elapsed time without taking control of the user's mouse.
            over(button);
            hoverTimer.Stop();
            AdvanceHover(l.MenuHoverDelay-1);
            check(dragMenu==null,"Grupa czeka na upływ zwłoki");
            AdvanceHover(l.MenuHoverDelay);
            wait(150);
            check(dragMenu?.IsOpen==true && Busy,"Otwarcie grupy podczas przeciągania");
            var child=(MenuItem)dragMenu!.Items[0];
            over(child);
            hoverTimer.Stop();
            AdvanceHover(l.MenuHoverDelay);
            wait(220);
            check(dragMenu?.IsOpen==true && child.IsSubmenuOpen && child.Items.OfType<MenuItem>().Any(),
                "Rozwinięcie podmenu podczas przeciągania");
        }
        finally{EndHover();host.Close();}
    }
}

static class Tests
{
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h, [Out] int[] r);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    public static int Run()
    {
        string output = AppContext.BaseDirectory;
        string report = Path.Combine(output, "test.txt");
        void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); File.AppendAllText(report, msg + " OK\n"); }
        File.WriteAllText(report, "");
        if(Environment.GetEnvironmentVariable("MFLB_PROFILE_CHECK") is string testProfile)
        {
            var real=Profile.Read(testProfile);
            var cloned=Profile.Parse(JsonSerializer.Serialize(real));
            foreach(var layout in cloned.Bars)
            {
                Program.Init(layout);
                using var renderer=new Strip(layout,true);
                foreach(var group in layout.Bar.Groups)renderer.Group(group);
            }
            Check(real.Bars.Count==cloned.Bars.Count && real.Bars.SelectMany(x=>x.Bar.Groups).Count()==cloned.Bars.SelectMany(x=>x.Bar.Groups).Count(),"Profil użytkownika 2.4.2");
        }
        var languageProfile = Profile.Parse("""{"Bars":[{"Name":"Mój pasek"}]}""");
        Check(languageProfile.InterfaceLanguage == null && languageProfile.Bars[0].Name == "Mój pasek",
            "Profil 2.3 zachowuje nazwę i wybiera język systemu");
        languageProfile.InterfaceLanguage = "en";
        Check(Profile.Clone(languageProfile).InterfaceLanguage == "en", "Zapis wyboru języka");
        try
        {
            UiText.Configure("en");
            using var english = new Strip(languageProfile.Bars[0], true);
            var englishEditor = new Editor(languageProfile, 0, 8);
            Check(englishEditor.Title == "MF Launch Bar · Settings" && englishEditor.Heading.Text == "General",
                "Angielski tytuł i nawigacja ustawień");
            Check(englishEditor.Body.Children.OfType<DockPanel>().Any(line =>
                line.Children.OfType<TextBlock>().Any(label => label.Text == "Language") &&
                line.Children.OfType<ComboBox>().Any(combo => Equals(combo.SelectedItem, "English"))),
                "Angielski przełącznik języka");
            Check(Program.Plugin("Dyski").Name == "Drives" && languageProfile.Bars[0].Name == "Mój pasek",
                "Angielska wtyczka i zachowana nazwa użytkownika");
            Check(UiText.Format("Zapisano ZIP · skróty: {result.count}", "Zapisano ZIP · skróty: {0}", 2)
                == "ZIP saved · shortcuts: 2", "Angielski komunikat z liczbą");
            englishEditor.Close();
        }
        finally { UiText.Configure("pl"); }
        var polishEditor = new Editor(languageProfile, 0, 8);
        Check(polishEditor.Heading.Text == "Ogólne" && polishEditor.Title == "MF Launch Bar · Ustawienia",
            "Polskie ustawienia");
        polishEditor.Close();
        Check(Program.Types.Count >= 13 && Program.Types.ContainsKey("NetSpeedTray"), "Wtyczki");
        using(var icon=Program.TrayIcon())
        using(var embedded=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!))
            Check(icon.Width>0 && embedded!=null && FileVersionInfo.GetVersionInfo(Environment.ProcessPath!).ProductName=="MF Launch Bar","MF Launch Bar · ikona EXE i zasobnika");
        var fixture = Directory.CreateDirectory(Path.Combine(Program.Home, "Test TLB")).FullName;
        Directory.CreateDirectory(Path.Combine(fixture, "Radio"));
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
        dynamic shortcut = shell.CreateShortcut(Path.Combine(fixture, "Odtwarzacz.lnk"));
        shortcut.TargetPath = Environment.ProcessPath!;
        shortcut.Arguments = "--test-link";
        shortcut.WorkingDirectory = fixture;
        shortcut.Save();
        File.WriteAllText(Path.Combine(fixture, "setup.ini"), "");
        File.WriteAllText(Path.Combine(fixture, "tlbdata.xml"), """<tlbdata><folder><layout><item name="Radio"/></layout></folder></tlbdata>""");
        var discovered=LocalPrograms.Discover([fixture,fixture]);
        Check(discovered.Length==1 && Path.GetFileName(discovered[0])=="Odtwarzacz.lnk","Wykrywanie skrótów bez duplikatów");
        foreach(var app in new[]{"NetSpeedTray","AIMP"})
        {
            var result=LocalPrograms.Find(app);
            Check(result.file==null || File.Exists(result.file),app+(result.file==null ? " brak ścieżki" : " wykryty"));
        }
        var sample = new Layout { PlacesName = "Biblioteki", PlacesLabel = false };
        sample.Bar.Groups.Add(new("Test TLB", [], false));
        TlbImport.Merge(sample, fixture);
        TlbImport.Merge(sample, fixture);
        var imported = Profile.Clone(sample).Bar.Groups.Single();
        Check(!imported.ShowName && imported.Folders.Count == 2 && imported.Folders[0].Browse &&
            imported.Folders[1].Name == "Odtwarzacz" && imported.Folders[0].Tlb, "Kolejność i ponowny import TLB");
        Check(Profile.Clone(sample).PlacesName == "Biblioteki" && !Profile.Clone(sample).PlacesLabel, "Miejsca");
        Check(sample.Bar.Disks.Caption(new DriveSpace("C:", 1073741824, 2147483648), true) == "1G", "Oddzielna litera dysku");
        var p = new Profile();
        p.Save(Program.FileName);
        var modified=Profile.Clone(p);
        modified.Bars[0].Name="Zmieniony";
        modified.Save(Program.FileName);
        modified.Save(Program.FileName);
        Check(Profile.Read(Directory.GetFiles(Profile.BackupDir,"*.json").Single()).Bars[0].Name==p.Bars[0].Name,"Jedna kopia poprzednich ustawień");
        Program.Current.AutoBackup=false;
        p.Save(Program.FileName);
        Check(Directory.GetFiles(Profile.BackupDir,"*.json").Length==1,"Wyłączenie kopii automatycznych");
        Program.Current.AutoBackup=true;
        File.WriteAllText(Path.Combine(fixture,"Radio","Stacja.lnk"),"test");
        var archive=Path.Combine(Program.Home,"test.zip");
        var exported=ProfileZip.Save(new Profile { Bars=[sample] },archive);
        var links=ProfileZip.Read(archive).Bars.Single().Bar.Groups.Single().Folders;
        Check(exported.count==2 && exported.missing==0 && links[1].Path!=imported.Folders[1].Path &&
            File.Exists(links[1].Path) && File.ReadAllText(Path.Combine(links[0].Path,"Stacja.lnk"))=="test","ZIP i przeniesienie podmenu");
        using(var invalid=System.IO.Compression.ZipFile.Open(archive,System.IO.Compression.ZipArchiveMode.Update))
            invalid.CreateEntry("Skróty/../obcy.lnk");
        bool rejected=false;
        try { ProfileZip.Read(archive); } catch(InvalidDataException) { rejected=true; }
        Check(rejected,"Odrzucenie błędnej ścieżki ZIP");
        var l = Profile.Read(Program.FileName).Bars[0]; Program.Init(l);
        Check(l.Bar.Groups.Count == p.Bars[0].Bar.Groups.Count && l.Bar.Skins.Count == p.Bars[0].Bar.Skins.Count, "Import profilu");
        void Wait(int ms)
        {
            var frame = new DispatcherFrame(); var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
            timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; }; timer.Start(); Dispatcher.PushFrame(frame);
        }
        void Render(FrameworkElement e, string name)
        {
            e.UpdateLayout();
            int w = (int)Math.Ceiling(e.ActualWidth), h = (int)Math.Ceiling(e.ActualHeight);
            var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(e); var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(bmp));
            using var file = File.Create(Path.Combine(output, name + ".png")); enc.Save(file);
        }
        if (Environment.GetCommandLineArgs().Contains("--test-nst"))
        {
            var widget=Program.Plugin("NetSpeedTray");
            var panel=widget.Create(new Context(new Settings(),new Options(),false,_=>{},_=>{}));
            var host=new Window { Content=panel, WindowStyle=WindowStyle.None, ResizeMode=ResizeMode.NoResize,
                ShowActivated=false, Topmost=true, ShowInTaskbar=false, Left=700, Top=160, SizeToContent=SizeToContent.WidthAndHeight };
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var handle=(nint)widget.GetType().GetField("window",flags)!.GetValue(widget)!;
            int[] RectOf() { var r=new int[4]; Check(GetWindowRect(handle,r),"Odczyt okna NST"); return r; }
            var before=RectOf();
            var origin=(int[])widget.GetType().GetField("original",flags)!.GetValue(widget)!;
            File.AppendAllText(report,$"NST przed testem ({before[0]}, {before[1]}), cel ({origin[0]}, {origin[1]})\n");
            before[2]+=origin[0]-before[0];before[3]+=origin[1]-before[1];
            before[0]=origin[0];before[1]=origin[1];
            try
            {
                host.Show();
                Wait(600);
                Wait(450);
                var barHandle=new WindowInteropHelper(host).Handle;
                var panelType=widget.GetType();
                var behind=panelType.GetMethod("CoveredByBar",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
                bool Covered()=> (bool)behind.Invoke(null,new object[]{handle,barHandle})!;
                var move=panelType.GetMethod("SetWindowPos",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!;
                var originalRect=RectOf();
                foreach(var surface in new[]{Brushes.DarkSlateGray,Brushes.WhiteSmoke,Brushes.Black})
                {
                    host.Background=surface;
                    Wait(250);
                    Check((bool)move.Invoke(null,new object[]{barHandle,(nint)(-1),0,0,0,0,(uint)19})! && Covered(),"Pasek zasłonił NST");
                    Wait(800);
                    Check(!Covered() && IsWindowVisible(handle) && originalRect.SequenceEqual(RectOf()),"NST wraca nad pasek bez zmiany położenia");
                }
                host.SizeToContent=SizeToContent.Manual;
                var width=host.ActualWidth;
                host.Width=60;
                Wait(350);
                Check(IsWindowVisible(handle),"NST pozostaje widoczny podczas zmiany szerokości");
                Wait(700);
                Check(IsWindowVisible(handle) && before.SequenceEqual(RectOf()),"Powrót NST przy trwałym braku miejsca");
                host.Width=width;
                host.SizeToContent=SizeToContent.WidthAndHeight;
                foreach(int dx in new[]{0,48})
                {
                    host.Left+=dx;
                    Wait(850);
                    var pos=panel.PointToScreen(new Point(16,0));
                    var r=RectOf();
                    Check(Math.Abs(r[0]-pos.X)<=1 && Math.Abs(r[1]-pos.Y)<=1 && IsWindowVisible(handle),"Położenie oryginalnego panelu NST");
                }
            }
            finally { widget.Stop();host.Close(); }
            // A change of edge creates the next plugin without waiting for Qt to restore its window.
            var vertical=Program.Plugin("NetSpeedTray");
            var column=vertical.Create(new Context(new Settings(),new Options(),false,_=>{},_=>{},new Launcher(Orientation.Vertical,_=>new Button(),_=>new Button())));
            var side=new Window {Content=column,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.DarkSlateGray,
                ShowActivated=false,ShowInTaskbar=false,Topmost=true,Left=320,Top=140,SizeToContent=SizeToContent.WidthAndHeight};
            try
            {
                var saved=(int[])vertical.GetType().GetField("original",flags)!.GetValue(vertical)!;
                Check(saved[0]==before[0] && saved[1]==before[1],"Zachowanie pozycji przy natychmiastowej zmianie orientacji");
                side.Show();Wait(1800);
                var handles=(List<nint>)vertical.GetType().GetField("thumbs",flags)!.GetValue(vertical)!;
                Check(handles.Count==4 && column.ActualWidth<200 && column.ActualHeight>=150,"Cztery widoki DWM w pionie");
                int PanelHash()
                {
                    var p=column.PointToScreen(new Point(18,6));
                    var q=column.PointToScreen(new Point(column.ActualWidth-12,column.ActualHeight-6));
                    using var frame=new System.Drawing.Bitmap((int)(q.X-p.X),(int)(q.Y-p.Y));
                    using(var g=System.Drawing.Graphics.FromImage(frame))
                        g.CopyFromScreen((int)p.X,(int)p.Y,0,0,frame.Size);
                    var hash=new HashCode();
                    for(int y=0;y<frame.Height;y++)
                        for(int x=0;x<frame.Width;x++) hash.Add(frame.GetPixel(x,y).ToArgb());
                    return hash.ToHashCode();
                }
                var firstFrame=PanelHash();
                Wait(2300);
                File.AppendAllText(report,firstFrame!=PanelHash()?"Zmiana obrazu NST OK\n":"Obraz NST bez zmiany\n");
                Check(handles.Count==4,"Utrzymanie połączenia NST");
            }
            finally{vertical.Stop();side.Close();}
            Wait(500);
            Check(before.SequenceEqual(RectOf()) && IsWindowVisible(handle),"Powrót z kolumny NST");
            return 0;
        }
        Program.Init(sample);
        sample.Bar.Pins.Add(new("Plik",Program.Home));
        sample.Opt("Grupy").Enabled=sample.Opt("Skróty").Enabled=true;
        using(var sorted=new Strip(sample,true))
        {
            var pin=sorted.Row.Children.OfType<StackPanel>().Single(x=>x.Tag.ToString()!.StartsWith("Skróty:"));
            sorted.Reorder(pin,0);
            using var again=new Strip(Profile.Clone(sample),true);
            Check(((StackPanel)again.Row.Children[0]).Tag.Equals(pin.Tag),"Przeniesienie ikony i zapis kolejności");
        }
        var playback = new Layout { Order = ["Muzyka", "Miejsca"] };
        playback.Opt("Muzyka").Enabled = playback.Opt("Miejsca").Enabled = true;
        using (var player = new Strip(playback, true))
        {
            var module = (StackPanel)((StackPanel)player.Row.Children[0]).Children[0];
            var song = (TextBlock)module.Children.OfType<Grid>().Single().Children[0];
            var neighbor = player.Row.Children[1];
            (Size,Point) MeasureTitle(string value)
            {
                song.Text = value;
                player.View.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                player.View.Arrange(new Rect(player.View.DesiredSize));
                return (player.View.DesiredSize,neighbor.TranslatePoint(new Point(),player.View));
            }
            var reference = MeasureTitle("");
            const string track = "Wi ii W — Zażółć gęślą jaźń ♪ 2026 · Wydanie koncertowe";
            Check(Enumerable.Range(0,track.Length).All(i=>MeasureTitle(track[i..])==reference),
                "Stałe wymiary paska i położenie sąsiedniej ikony przy przewijaniu tytułu");
        }
        Check(Strip.Matches("AIMP.exe, Code","aimp",_=>false) && Strip.Matches("+AIMP","Code",x=>x=="AIMP") && !Strip.Matches("Code","aimp",_=>false),"Reguły aktywnej aplikacji");
        var nested=new FolderLink("Wirtualny",""){Children=[new("Test",Program.Home,true)]};
        var tree=new FolderGroup("Drzewo",[nested,new("Sekcja",""){Divider=true,Collapsible=true},new("Test",Program.Home){BreakBefore=true}]){Columns=2,Typeface=new LabelFont("Georgia",15,System.Drawing.FontStyle.Bold)};
        var treeProfile=new Profile();
        treeProfile.Bars[0].Bar.Groups.Add(tree);
        ProfileZip.Save(treeProfile,archive);
        Check(ProfileZip.Read(archive).Bars[0].Bar.Groups[0].Folders[0].Children?.Count==1,"ZIP podmenu wirtualnego");
        using(var model=new Strip(treeProfile.Bars[0],true))
        {
            var popup=model.Group(tree);
            popup.Measure(new Size(900,600));popup.Arrange(new Rect(popup.DesiredSize));
            Check(popup.Items.Count==3 && ((MenuItem)popup.Items[0]).HasItems,"Wirtualne podmenu i kolumny");
            Check(popup.Items[0] is MenuItem mi && mi.FontFamily.Source=="Georgia" && mi.FontSize==20 && mi.FontWeight==FontWeights.Bold,"Czcionka grupy w menu");
            Render(popup,"kolumny");
        }
        Check(Strip.CleanName("Example.exe — skrót .lnk")=="Example" && Strip.CleanName("App - Shortcut.lnk")=="App","Nazwy skrótów PL i EN");
        var clonedTree=Strip.Duplicate(nested);
        Check(clonedTree.BarId!=nested.BarId && clonedTree.Children![0].BarId!=nested.Children![0].BarId,"Niezależna kopia podmenu");
        var linkWindow=new LinkDialog(nested.Children![0],0){ShowInTaskbar=false,ShowActivated=false,WindowStartupLocation=WindowStartupLocation.Manual,Left=-12000,Top=-12000};
        linkWindow.Show();Wait(100);
        var tabs=((DockPanel)linkWindow.Content).Children.OfType<TabControl>().Single();
        Check(tabs.Items.Count==7,"Siedem zakładek właściwości");
        for(int index=0;index<tabs.Items.Count;index++){tabs.SelectedIndex=index;Wait(30);}
        linkWindow.Close();
        var custom=Profile.Clone(treeProfile);
        custom.Bars[0].Menu.Commands=["remove","copy"];
        using(var model=new Strip(custom.Bars[0],true))
        {
            var commands=new ContextMenu();
            model.FileActions(commands,nested.Children[0],nested.Children,null);
            Check(commands.Items.Count==2 && ((MenuItem)commands.Items[1]).Header.ToString()=="Kopiuj","Własny układ menu PPM");
        }
        Check(Strip.TargetPath(Path.Combine(fixture,"Odtwarzacz.lnk"),out var parameters)==Environment.ProcessPath && parameters=="--test-link","Odczyt celu i argumentów LNK");
        var searchLayout=Profile.Clone(treeProfile.Bars[0]);
        searchLayout.Bar.Groups[0].Folders[0].Children![0]=new FolderLink("Revo Test",Program.Home);
        using(var model=new Strip(searchLayout,true))
        {
            var result=model.Group(searchLayout.Bar.Groups[0]);
            var keyboard=InputManager.Current.PrimaryKeyboardDevice;
            result.RaiseEvent(new TextCompositionEventArgs(keyboard,new TextComposition(InputManager.Current,result,"rev")){
                RoutedEvent=TextCompositionManager.PreviewTextInputEvent});
            Check(result.Items.Count==2 && ((MenuItem)result.Items[1]).Header.ToString()!.Contains("Revo Test"),"Szukanie w podmenu");
        }
        var savedProfile = Program.Current;
        var targetBar = new Layout { Name="Drugi pasek", Order=["Dyski","Zegar"] };
        targetBar.Opt("Dyski").Enabled=targetBar.Opt("Zegar").Enabled=true;
        Program.Current=new Profile { Bars=[new Layout(),targetBar] };
        using (var shortcuts=new Strip(targetBar,true))
        {
            foreach(var section in shortcuts.Row.Children.OfType<StackPanel>())
            {
                var control=(FrameworkElement)section.Children[0];
                var item=control.ContextMenu!.Items.OfType<MenuItem>().Single();
                string? heading=null;
                int selected=-1;
                Application.Current.Dispatcher.InvokeAsync(()=>{
                    var dialog=Application.Current.Windows.OfType<Editor>().Single();
                    heading=dialog.Heading.Text;
                    selected=dialog.Selector.SelectedIndex;
                    dialog.Close();
                },DispatcherPriority.ApplicationIdle);
                item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,item));
                Check(heading==(string)section.Tag && selected==1,"Menu → "+section.Tag+" na drugim pasku");
            }
        }
        Program.Current=savedProfile;
        var wide=new Layout { MinLength=620, Order=["Miejsca"] };
        var sized=new BarWindow(wide,false);
        sized.Show(); Wait(350);
        Check(sized.ActualWidth>=619,"Poszerzenie paska");
        var hwnd = new WindowInteropHelper(sized).Handle;
        var root = (Grid)sized.Content;
        var row = (StackPanel)root.Children.OfType<ScrollViewer>().Single().Content;
        StackPanel Cell(string id) => row.Children.OfType<StackPanel>().Single(x=>x.Tag.Equals(id));
        NativeMenu.Show(Path.Combine(fixture,"setup.ini"),hwnd,0,0,true);
        Check(true,"Pobranie menu systemowego");
        var edited=new Profile();
        TlbImport.Merge(edited.Bars[0],fixture);
        var folders=edited.Bars[0].Bar.Groups.Single().Folders;
        var radio=folders.Single(x=>x.Browse);
        var children=TlbImport.Read(radio.Path);
        var station=children.Single();
        var localize=TlbImport.Localize(folders,radio,children,null);
        var oldProfile=Program.Current;
        Program.Current=edited;
        using(var model=new Strip(edited.Bars[0],true))
        {
            var group=edited.Bars[0].Bar.Groups[0];
            var samplePath=Path.Combine(fixture,"Odtwarzacz.lnk");
            DragEventArgs SendFile(UIElement target,RoutedEvent routed)
            {
                var data=new DataObject(DataFormats.FileDrop,new[]{samplePath,samplePath});
                var args=(DragEventArgs)Activator.CreateInstance(typeof(DragEventArgs),
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic,null,
                    new object[]{data,DragDropKeyStates.LeftMouseButton,DragDropEffects.Link|DragDropEffects.Move,target,new Point(2,2)},null)!;
                args.RoutedEvent=routed;
                target.RaiseEvent(args);
                return args;
            }
            model.CheckDragHover(group,target=>SendFile(target,UIElement.DragOverEvent),Wait,Check);
            var dropMenu=model.Group(group);
            var dropRadio=(MenuItem)dropMenu.Items[0];
            Check(SendFile(dropRadio,UIElement.DragOverEvent).Effects==DragDropEffects.Link,"Przeciąganie z pulpitu bez przenoszenia pliku");
            Check(SendFile(dropRadio,UIElement.DropEvent).Handled &&
                folders[0].Children is {Count:2} added && added[1].Name=="Odtwarzacz" &&
                added[1].Path!=samplePath && File.Exists(added[1].Path) && TlbImport.Read(radio.Path).Count==1 &&
                File.Exists(samplePath),"Upuszczenie na podmenu TLB bez duplikatów i zmian na dysku");
            var localMenu=model.Group(group);
            Check(SendFile((MenuItem)localMenu.Items[0],UIElement.DropEvent).Effects==DragDropEffects.None &&
                folders[0].Children?.Count==2,"Powtórne upuszczenie w lokalnym podmenu");
            var storedPath = folders[0].Children![1].Path;
            File.Delete(samplePath);
            dynamic savedLink = shell.CreateShortcut(storedPath);
            Check(File.Exists(storedPath) && savedLink.TargetPath == Environment.ProcessPath &&
                savedLink.Arguments == "--test-link" && savedLink.WorkingDirectory == fixture,
                "Cel, parametry i katalog skrótu po usunięciu oryginału");
            File.Copy(storedPath, samplePath);
            folders[0]=radio;
            var opened=model.Group(edited.Bars[0].Bar.Groups[0]);
            opened.Placement=System.Windows.Controls.Primitives.PlacementMode.AbsolutePoint;
            opened.HorizontalOffset=410;opened.VerticalOffset=210;
            opened.IsOpen=true;Wait(150);
            var radioItem=(MenuItem)opened.Items[0];
            radioItem.IsSubmenuOpen=true;Wait(160);
            var stationItem=radioItem.Items.OfType<MenuItem>().Single();
            var rightClick=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Right){
                RoutedEvent=UIElement.PreviewMouseRightButtonUpEvent,Source=stationItem.Icon};
            stationItem.RaiseEvent(rightClick);
            Wait(130);
            Check(model.ActiveActions==stationItem && stationItem.IsSubmenuOpen && opened.IsOpen && radioItem.IsSubmenuOpen && stationItem.Items.OfType<TextBlock>().Any(x=>x.Text==station.Name),$"PPM na ikonie programu w podmenu (obsłużono {rightClick.Handled}, akcje {model.ActiveActions?.IsSubmenuOpen}, grupa {opened.IsOpen})");
            var commands=model.ActiveActions!;
            var unpin=commands.Items.OfType<MenuItem>().Single(x=>x.Header.ToString()=="Odepnij skrót");
            commands.IsSubmenuOpen=false;
            Wait(100);
            Check(!stationItem.HasItems && model.ActiveActions==null && opened.IsOpen && radioItem.IsSubmenuOpen,
                "Powrót do grupy po zamknięciu poleceń");
            opened.IsOpen=false;
            unpin.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,unpin));
            Check(Profile.Read(Program.FileName).Bars[0].Bar.Groups[0].Folders[0].Children?.Count==0 &&
                File.Exists(station.Path),"PPM · odpięcie w podmenu bez usuwania pliku");
            Check(Editor.ReplaceFile(station,"nowy.exe").BarId==station.BarId,"Naprawa skrótu bez utraty identyfikatora");
        }
        Program.Current=oldProfile;
        var places = Cell("Miejsca");
        var first = Profile.Clone(wide);
        first.Order.AddRange(["Zegar","NetSpeedTray"]);
        first.Opt("Zegar").Enabled=first.Opt("NetSpeedTray").Enabled=true;
        sized.Update(first,false);
        var nst = Cell("NetSpeedTray").Children[0];
        var clock = Cell("Zegar");
        var changed = Profile.Clone(first);
        changed.Background=0x284779;
        changed.Bar.Seconds=!changed.Bar.Seconds;
        sized.Update(changed,false);
        Wait(300);
        Check(new WindowInteropHelper(sized).Handle==hwnd && places==Cell("Miejsca") &&
            nst==Cell("NetSpeedTray").Children[0] && clock!=Cell("Zegar"),"Zmiana zegara i tła bez restartu okna, Miejsc i NST");
        changed=Profile.Clone(changed);
        changed.Opt("Zegar").Enabled=false;
        sized.Update(changed,false);
        Check(row.Children.Count==3 && places==Cell("Miejsca"),"Wyłączanie pojedynczej wtyczki");
        sized.Close();
        string cascade = Path.Combine(output, "test-menu.json");
        if (File.Exists(cascade))
        {
            var original=Profile.Read(cascade);
            var example=Profile.Clone(original);
            var g=example.Bars[0].Bar.Groups.FindIndex(group=>group.Name=="Muzyka");
            if(g>=0 && example.Bars[0].Bar.Groups[g].Folders.Any(link=>link.Name=="Video" && link.Tlb))
            {
                var dlg=new Editor(example,0,4,g){ShowActivated=false,ShowInTaskbar=false,Left=-12000,Top=-12000,WindowStartupLocation=WindowStartupLocation.Manual};
                dlg.Show();Wait(200);
                dlg.Body.Children.OfType<WrapPanel>().SelectMany(w=>w.Children.OfType<Button>())
                    .First(x=>x.Content.ToString()!.Contains("Pokaż skróty w „Video”")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Wait(180);
                Check(dlg.Body.Children.OfType<Expander>().Any(),"Muzyka → Video · programy w ustawieniach");
                dlg.Close();
            }
            var stats=ProfileZip.Save(original,archive);
            var restored=ProfileZip.Read(archive);
            Check(restored.Bars[0].Bar.Skins.Count==original.Bars[0].Bar.Skins.Count &&
                restored.Bars[0].Bar.Groups.Count==original.Bars[0].Bar.Groups.Count,
                $"Odczyt ZIP profilu, skróty {stats.count}, brakujące {stats.missing}");
            var ml = restored.Bars[0];
            foreach(int edgeId in new[]{0,2})
            {
                var layout=Profile.Clone(ml); layout.Edge=edgeId;
                using var sideStrip=new Strip(layout,true);
                var host=new Window{Content=sideStrip.View,SizeToContent=SizeToContent.WidthAndHeight,ShowActivated=false,ShowInTaskbar=false,Left=-12000,Top=-12000};
                host.Show(); Wait(700);
                var firstThree=sideStrip.Row.Children.OfType<StackPanel>().Take(3).Select(c=>c.Tag.ToString());
                Check(sideStrip.View.ActualWidth<=layout.SideWidth+1 && firstThree.SequenceEqual(new[]{"Zegar","Dyski","NetSpeedTray"}),"Układ boczny "+edgeId);
                Render(sideStrip.View,"pion-"+edgeId);host.Close();
            }
            foreach (var skin in ml.Bar.Skins)
            {
                if (skin.Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) continue;
                ml.Switch(skin.Name);
                ml.Bar.SkinBar = true;
                Check(ml.ActiveMenuSkin() == skin, "Dziedziczenie " + skin.Name);
                using var sampleStrip = new Strip(ml, true, menuOnly: true);
                var menuRoot = sampleStrip.Group(ml.Bar.Groups.Single(g => g.Name == "Narzędzia"));
                menuRoot.Placement = System.Windows.Controls.Primitives.PlacementMode.AbsolutePoint;
                menuRoot.HorizontalOffset = 400;
                menuRoot.VerticalOffset = 200;
                menuRoot.IsOpen = true;
                Wait(300);
                var programs = menuRoot.Items.OfType<MenuItem>().Single(i => i.Header.ToString() == "Programy");
                programs.IsSubmenuOpen = true;
                Wait(400);
                var popup = (System.Windows.Controls.Primitives.Popup)programs.Template.FindName("PART_Popup", programs);
                Check(popup.IsOpen && programs.Items.Count == 10 && menuRoot.Items.Count == 6, "Narzędzia → Programy");
                Check(menuRoot.Foreground is SolidColorBrush fg && programs.Foreground is SolidColorBrush arrowInk &&
                    programs.Items.OfType<MenuItem>().All(item => item.Foreground is SolidColorBrush itemInk && itemInk.Color == fg.Color)
                    && fg.Color == arrowInk.Color && fg.Color == Paint(MenuInk(ml)).Color, "Kolor tekstu na obu poziomach");
                Render(menuRoot, "narzedzia-" + skin.Name);
                Render((FrameworkElement)popup.Child, "programy-" + skin.Name);
                programs.IsSubmenuOpen = false;
                Wait(100);
                Check(!popup.IsOpen && menuRoot.IsOpen, "Zamknięcie podmenu");
                menuRoot.IsOpen = false;
            }
        }
        var settingsTest=new Profile();
        TlbImport.Merge(settingsTest.Bars[0],fixture);
        var settingsWindow=new Editor(settingsTest,0,4,0){ShowActivated=false,ShowInTaskbar=false,Left=-12000,Top=-12000,WindowStartupLocation=WindowStartupLocation.Manual};
        settingsWindow.Show(); Wait(150);
        settingsWindow.Body.Children.OfType<WrapPanel>().SelectMany(w=>w.Children.OfType<Button>())
            .First(x=>x.Content.ToString()!.Contains("Pokaż skróty w „Radio”")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Wait(150);
        Check(settingsWindow.Body.Children.OfType<Expander>().Count()==1 && settingsTest.Bars[0].Bar.Groups.Single().Folders[0].Children==null,"Odczyt skrótów z folderu w ustawieniach bez zapisu");
        var entryPanel=(StackPanel)settingsWindow.Body.Children.OfType<Expander>().Single().Content;
        entryPanel.Children.OfType<WrapPanel>().SelectMany(w=>w.Children.OfType<Button>()).First(x=>x.Content.ToString()=="Odepnij skrót")
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(settingsTest.Bars[0].Bar.Groups.Single().Folders[0].Children?.Count==0 && File.Exists(station.Path),"Odepnij z ustawień bez zmiany oryginału");
        settingsWindow.Close();
        var editorProfile=Profile.Clone(p);
        editorProfile.Bars[0].Bar.Groups.Add(tree);
        var editor = new Editor(editorProfile, 0, 0) { ShowActivated = false, ShowInTaskbar = false, Left = -12000, Top = -12000, WindowStartupLocation = WindowStartupLocation.Manual };
        editor.Show(); Wait(300);
        Check(editor.Icon!=null && editor.Title.Contains("MF Launch Bar"), "MF · ikona ustawień");
        var palette = editor.Body.Children.OfType<Palette>().Single();
        palette.Hex.Text = "#D03087";
        Check(palette.RGB[0].Text == "208" && palette.RGB[1].Text == "48" && palette.RGB[2].Text == "135", "HEX na RGB");
        palette.RGB[1].Text = "200";
        Check(palette.Hex.Text == "#D0C887" && Palette.ConvertHSV(120, 1, 1) == 0x00ff00, "RGB i HSV");
        editor.Navigate(4);
        editor.Body.Children.OfType<DockPanel>().SelectMany(d=>d.Children.OfType<ComboBox>()).First().SelectedIndex=2;
        Wait(350);
        Check(editor.Body.Children.OfType<WrapPanel>().SelectMany(w=>w.Children.OfType<Button>()).Any(b=>b.Content?.ToString()?.Contains("Zmień czcionkę")==true),"Przycisk wyboru czcionki grupy");
        Render((FrameworkElement)editor.Content,"czcionka-grupy");
        editor.Navigate(1);
        for (int i = 0; i < 9; i++)
        {
            editor.Navigate(i); Wait(330);
            if(i==3)
            {
                var nstBox=editor.Body.Children.OfType<DockPanel>().SelectMany(d=>d.Children.OfType<Expander>())
                    .Single(e=>e.Header is StackPanel);
                var title=(StackPanel)nstBox.Header;
                Check(title.ToolTip is ToolTip {Content:TextBlock notes} && notes.Text.Contains("opóźnieniem") &&
                    notes.Text.Contains("pasek zadań") && title.Children.OfType<Border>().Any(b=>b.Child is TextBlock t && t.Text.Contains("Opcja")),
                    "NST · oznaczenie i dymek o autoukrywaniu");
                nstBox.BringIntoView(); Wait(150);
            }
            if (i == 0 || i == 3 || i == 2 || i == 7) Render((FrameworkElement)editor.Content, "opcje" + i);
        }
        Check(editor.Body.Children.OfType<CheckBox>().Any(c=>c.Content.ToString()!.Contains("po zalogowaniu")),"Opcja autostartu");
        for(int page=9;page<editor.Nav.Items.Count;page++){editor.Navigate(page);Wait(60);Check(editor.Body.Children.Count>0,"Ustawienia "+editor.Heading.Text);}
        editor.Navigate(1); Wait(330);
        var handleRow=editor.Body.Children.OfType<DockPanel>().SelectMany(d=>d.Children.OfType<DockPanel>())
            .Single(d=>d.Children.OfType<Border>().Any(b=>b.Child is Border));
        var previewHandle=handleRow.Children.OfType<Border>().Single();
        var thickness=handleRow.Children.OfType<Slider>().Single();
        thickness.Value=12;
        editor.Scroll.ScrollToBottom(); Wait(330);
        Check(Math.Abs(previewHandle.ActualWidth-2*96/2.54)<1 && previewHandle.Child is Border swatch &&
            (swatch.Height==12 || swatch.Width==12),"Podgląd 2 cm przy suwaku uchwytu");
        Render((FrameworkElement)editor.Content,"uchwyt");
        editor.Close();
        var copy = Profile.Clone(p);
        copy.Bars[0].Background = 0x143497; copy.Bars[0].Bar.SkinBar = false;
        copy.Bars.Add(new Layout { Edge = 3 });
        copy.Save(Program.FileName);
        var checkedProfile = Profile.Read(Program.FileName);
        Check(checkedProfile.Bars.Count == 2 && checkedProfile.Bars[0].Background == 0x143497 && !checkedProfile.Bars[0].Bar.SkinBar, "Kolor i dwa paski po zapisie");
        for (int i = 0; i < 8; i++) { var fast = new Strip(l, true); fast.Dispose(); Wait(12); }
        Check(editor.Nav.Items.Count>=16, "Strony ustawień 2.5");
        foreach (var o in l.Modules.Values) o.Enabled = true;
        l.Bar.Groups.Add(new FolderGroup("Test", [new FolderLink("Folder", Program.Home, true)]));
        l.Bar.Pins.Add(new FolderLink("Program", Environment.ProcessPath!));
        l.Opt("Dyski").Skin = null; l.Bar.Disks.OnlyListed = false; l.Bar.Disks.Rules.Clear();
        var strip = new Strip(l, true);
        var window = new Window { Content = strip.View, SizeToContent = SizeToContent.WidthAndHeight, ShowActivated = false, ShowInTaskbar = false, Left = -12000, Top = -12000 };
        window.Show(); Wait(1100); Render(strip.View, "pasek");
        var menu = strip.View.ContextMenu!;
        menu.Measure(new Size(450, 600)); menu.Arrange(new Rect(menu.DesiredSize)); Render(menu, "menu");
        window.Close(); strip.Dispose();
        var diskGrid = strip.Row.Children.OfType<StackPanel>().SelectMany(x => x.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>()).Single();
        Check(diskGrid.Tag == null && diskGrid.Children.Count > 0, "Dyski po odczycie asynchronicznym");
        Check(strip.Row.Children.Count >= 11, "Renderowanie wtyczek");
        foreach (int edge in new[] { 0, 1, 2, 3 })
        {
            l.Edge = edge; l.Bar.AutoHide = true;
            var w = new BarWindow(l, false) { ShowActivated = false, ShowInTaskbar = false };
            l.Delay = 500; w.Show(); Wait(edge == 1 ? 3400 : 320); if (edge == 1) Check(w.ActualHeight <= 5, "Autoukrywanie"); Check(w.ActualWidth > 2 && w.ActualHeight > 2, "Krawędź " + edge); w.Close();
        }
        var undoProfile=new Profile{Hotkey=false};
        undoProfile.Bars[0].Bar.ReserveSpace=false;
        undoProfile.Bars[0].Bar.Groups.Add(Profile.Clone(tree));
        undoProfile.Save(Program.FileName);
        Program.Current=Profile.Clone(undoProfile);
        Program.Current.Bars[0].Bar.Groups.Clear();
        Program.Current.Save(Program.FileName);
        Program.Undo();
        Check(Profile.Read(Program.FileName).Bars[0].Bar.Groups.Single().Folders[0].Children!.Count==1,"Cofnięcie usunięcia grupy z podmenu");
        Check(!File.Exists(Path.Combine(Program.Home, "Logi", "pasek.log")), "Brak wyjątków");
        return 0;
    }
}
















