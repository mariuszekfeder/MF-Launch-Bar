using System.Windows.Controls.Primitives;
using System.Windows.Markup;
sealed partial class Strip : IDisposable
{
    Layout l;
    Settings b => l.Bar;
    readonly bool preview;
    public readonly Border TagView=new(){Visibility=Visibility.Collapsed,IsHitTestVisible=false};
    public Grid View;
    public StackPanel Row;
    readonly Dictionary<string,(IWidget plugin, DispatcherTimer timer, FrameworkElement element)> widgets = [];
    readonly Dictionary<string,string> signatures = [];
    string? nstOptions;
    readonly Button settings = null!;
    string appearance = "", lastMenuStyle = "";
    void Stop(string id)
    {
        if (!widgets.Remove(id,out var item)) return;
        item.timer.Stop();
        try { item.plugin.Stop(); } catch(Exception e) { Program.Log(e); }
    }
    int menus;
    public bool Busy => Program.Editing || menus > 0 || DragBusy;
    public void Dispose() { monitorTimer.Stop();monitors.Clear(); StopWatching(); EndHover(); watch.Stop(); foreach(var id in widgets.Keys.ToArray()) Stop(id); }
    public Strip(Layout layout, bool sample, bool menuOnly = false)
    {
        l = layout; preview = sample;
        monitorTimer.Tick+=(_,_)=>{foreach(var render in monitors.Values.ToArray())render();};watch.Tick+=(_,_)=>Watch();
        bool vertical = l.Edge % 2 == 0;
        View = Frame(l);
        Row = new StackPanel { Orientation = vertical ? Orientation.Vertical : Orientation.Horizontal, Margin = Insets(l) };
        if (menuOnly) return;
        var scroll = new ScrollViewer
        {
            Content = Row,
            HorizontalScrollBarVisibility = vertical ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = vertical ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled
        };
        View.Children.Add(scroll);
        if (!sample) {EnableSorting(vertical);LayoutDrop();}
        settings = Btn("☰", () => {if(Program.Editing)Program.EndLayout(true);else Program.Edit(l);}); settings.FontSize = 19; settings.Margin = new Thickness(2, 0, 2, 0);
        settings.ToolTip = UiText.Get("Ustawienia"); Row.Children.Add(settings);
        Update(layout);
        View.Children.Add(TagView);

        hoverTimer.Tick+=TickHover; switchTimer.Tick+=FollowPointer;
        AcceptDrag(View);
        View.Drop+=(_,e)=>DropHere(e,b.Pins,b.Pins.Count,()=>l.Opt("Skróty").Enabled=true);
        View.IsHitTestVisible = !sample;
    }
    string StyleKey(string? skin) => JsonSerializer.Serialize(new { l.Edge, l.Background, l.Ink, l.Glass, l.Shadow,
        b.Theme, b.Radius, b.OpacityPercent, b.SkinBar, Skin=l.Skin(skin ?? b.ActiveSkin) });

    string Signature(string id, Options o)
    {
        object? data = id switch
        {
            "Dyski" => b.Disks,
            "Zegar" => new { b.Clock, b.Seconds, b.Accent },
            WindowsId or ToolsId=>new{look=l.ButtonLooks.GetValueOrDefault(id),l.Desktop.Count},
            "Miejsca" => new { look=l.ButtonLooks.GetValueOrDefault("places"), l.PlacesLabel, l.PlacesFont, l.PlacesIcon, l.PlacesName, b.FolderIconSize, l.Tips,l.Menu.Locked,l.Menu.Commands, l.Menu.RichTips, l.Menu.TipDelay },
            "Grupy" => new { looks=b.Groups.Select(g=>l.ButtonLooks.GetValueOrDefault("g:"+g.BarId)), b.Groups, b.FolderIconSize, l.Tips,l.Menu.Locked,l.Menu.Commands, l.Menu.RichTips, l.Menu.TipDelay },
            "Skróty" => new { l.Desktop.Indicators, looks=b.Pins.Select(g=>l.ButtonLooks.GetValueOrDefault("p:"+g.BarId)), b.Pins, b.FolderIconSize, b.ProgramIconSize, b.ShowLabels, l.ShortcutArrows, l.Tips,l.Menu.Locked,l.Menu.Commands, l.Menu.RichTips, l.Menu.TipDelay },
            _ => null
        };
        return JsonSerializer.Serialize(new { data, o.Values, skin=o.Skin==null ? null : StyleKey(o.Skin) });
    }

    public void Update(Layout next)
    {
        // Buttons retain their original records in their click handlers.
        if (next != l && !preview)
        {
            if (JsonSerializer.Serialize(b.Groups)==JsonSerializer.Serialize(next.Bar.Groups)) next.Bar.Groups=b.Groups;
            if (JsonSerializer.Serialize(b.Pins)==JsonSerializer.Serialize(next.Bar.Pins)) next.Bar.Pins=b.Pins;
        }
        l=next;
        var style=StyleKey(null);
        var menuStyle=JsonSerializer.Serialize(new { Program.Editing,main=l.ButtonLooks.GetValueOrDefault("main"),style,l.Menu,l.Highlight,l.WrapLabels,l.MenuSize,l.MenuFont,l.MenuPoints,l.CaptionPoints,l.CaptionFont,l.MenuCaptions,b.SkinMenu });
        bool restyle=menuStyle!=lastMenuStyle;
        lastMenuStyle=menuStyle;
        if (appearance.Length!=0 && appearance!=style)
        {
            var fresh=Frame(l);
            var surface=fresh.Children[0];
            fresh.Children.RemoveAt(0);
            View.Children.RemoveAt(0);
            View.Children.Insert(0,surface);
            TextBlock.SetForeground(View,TextBlock.GetForeground(fresh));
            View.Resources[typeof(Button)]=fresh.Resources[typeof(Button)];
        }
        appearance=style;
        TagView.Background=Paint(l.TagColor);
        bool side=l.Edge%2==0;
        settings.HorizontalAlignment=side?HorizontalAlignment.Center:HorizontalAlignment.Stretch;
        View.MaxWidth=side?Math.Clamp(l.SideWidth,120,420):double.PositiveInfinity;
        Row.Margin=side ? new Thickness(6,10,6,10) : Insets(l);
        Row.HorizontalAlignment=side?HorizontalAlignment.Center:HorizontalAlignment.Left;
        Row.VerticalAlignment=VerticalAlignment.Center;
        ToolTipService.SetIsEnabled(View,l.Tips);
        if(restyle){
        settings.Tag="main";
        settings.ClearValue(Control.BackgroundProperty);settings.ClearValue(Control.ForegroundProperty);
        settings.ClearValue(Control.FontFamilyProperty);settings.ClearValue(Control.FontStyleProperty);settings.ClearValue(Control.FontWeightProperty);settings.FontSize=19;
        settings.Content=Program.Editing?"✓":"☰";
        settings.ToolTip=Program.Editing?T("Zapisz układ · PPM, aby anulować","Save layout · right-click to cancel"):Get("Ustawienia");
        settings.ContextMenu=MainMenu();
        if(!Program.Editing)PersonalButton(settings,new(){Name=Get("Ustawienia"),Size=19},"☰");
        }
        if(restyle) View.ContextMenu=MainMenu();
        var existing=Cells().ToLookup(c=>((string)c.Tag).Split(':')[0]);
        var desired=new List<StackPanel>();
        foreach(var id in signatures.Keys.ToArray())
            if(!l.Order.Contains(id) || !l.Opt(id).Enabled) { Stop(id); signatures.Remove(id); }
        foreach (string id in l.Order)
        {
            var o = l.Opt(id); if (!o.Enabled) continue;
            if(side && id=="Dyski"){ o=Profile.Clone(o); o.Values["sideColumns"]=l.SideColumns.ToString(); }
            if(side && id=="NetSpeedTray"){o=Profile.Clone(o);o.Values["sideMode"]=l.SideNst.ToString();o.Values["width"]=l.SideWidth.ToString();}
            var keyNow=Signature(id,o);
            if (existing.Contains(id) && signatures.GetValueOrDefault(id)==keyNow)
            {
                if(widgets.TryGetValue(id,out var running))
                    { var interval=TimeSpan.FromSeconds(Math.Clamp(o.Interval,1,3600)); if(running.timer.Interval!=interval) running.timer.Interval=interval; }
                if(restyle)
                    foreach(var cell in existing[id]) RefreshMenus(cell);
                desired.AddRange(existing[id]);
                continue;
            }
            signatures[id]=keyNow;
            if(id=="NetSpeedTray"){
                var values=JsonSerializer.Serialize(o.Values);
                if(values!=nstOptions)Stop(id);
                nstOptions=values;
            }else Stop(id);
            var section = new StackPanel { Orientation = Row.Orientation, VerticalAlignment = VerticalAlignment.Center };
            if (id == "Miejsca")
            {
                var name = string.IsNullOrWhiteSpace(l.PlacesName) || l.PlacesName == "Miejsca" ? UiText.Get("Miejsca") : l.PlacesName;
                var places = Shortcut(l.PlacesLabel ? name + "  ▾" : name, "", true, l.PlacesIcon, l.PlacesLabel);
                ApplyTypeface(places,l.PlacesFont);
                var actions = Menu();
                Add(actions, UiText.Get("Edytuj „Miejsca”…"), () => Program.Edit(l, 4, -2));
                places.ContextMenu = actions;places.Tag="places";
                PersonalButton(places,new(){Name=name,Label=l.PlacesLabel,Image=l.PlacesIcon,Font=l.PlacesFont,Size=b.FolderIconSize});
                places.Click += (_, _) => Show(places, Places()); section.Children.Add(places);
            }
            else if(id is WindowsId or ToolsId)
            {
                var tool=new Button{Content=id==WindowsId?"▣":"⚒",ToolTip=id==WindowsId?T("Otwarte okna","Open windows"):T("Narzędzia Windows","Windows tools"),FontSize=22,MinWidth=36};
                BindDesktopButton(tool,id);
                section.Children.Add(tool);
            }
            else if (Program.Types.ContainsKey(id))
            {
                try
                {
                    FrameworkElement element;
                    if(id=="NetSpeedTray" && widgets.TryGetValue(id,out var nst))
                    {
                        element=nst.element;
                        ((Panel)element.Parent).Children.Remove(element);
                        element.Margin=default;
                    }
                    else
                    {
                    var plugin = Program.Plugin(id);
                    element = plugin.Create(new Context(b, o, preview || (Program.Testing && id=="NetSpeedTray"), x => Open(x), Program.Notify, new Launcher(Row.Orientation, GroupButton, PinButton)));
                    if(id=="Dyski" && !preview)BindDriveMenu(element);
                    if (element.Visibility == Visibility.Collapsed) { plugin.Stop(); continue; }
                    if (element.ContextMenu == null)
                    {
                        var m = Menu();
                        string label = id switch
                        {
                            "Zegar" => UiText.Get("Ustawienia zegara…"),
                            "Dyski" => UiText.Get("Ustawienia dysków…"),
                            _ => UiText.Get("Ustawienia · ") + plugin.Name
                        };
                        Add(m, label, () => Program.Edit(l, Editor.ModuleSection(id)));
                        element.ContextMenu = m;
                    }
                    else ApplyMenu(element.ContextMenu, null);
                    var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(Math.Clamp(o.Interval, 1, 3600)) };
                    t.Tick += (_, _) => { try { long start=Stopwatch.GetTimestamp(),before=GC.GetAllocatedBytesForCurrentThread(); plugin.Tick(); WidgetStats.Record(id,start,before); } catch (Exception e) { t.Stop(); Program.Log(e); element.ToolTip = e.Message; } };
                    widgets[id]=(plugin,t,element); if (!preview) t.Start();
                    }
                    if (id is "Grupy" or "Skróty" && element is StackPanel items)
                    {
                        var buttons = items.Children.Cast<FrameworkElement>().ToArray();
                        items.Children.Clear();
                        for (int i=0; i<buttons.Length; ++i)
                        {
                            var key = id + ":" + (id=="Grupy" ? b.Groups[i].BarId : b.Pins[i].BarId);
                            var cell = new StackPanel { Tag=key, Background=Brushes.Transparent, VerticalAlignment=VerticalAlignment.Center };
                            if (o.Skin == null) cell.Children.Add(buttons[i]);
                            else
                            {
                                var tile=Frame(l,false,o.Skin);
                                buttons[i].Margin=new Thickness(9,4,9,4);
                                tile.Children.Add(buttons[i]);
                                cell.Children.Add(tile);
                            }
                            desired.Add(cell);
                        }
                        continue;
                    }
                    if (o.Skin != null) { var frame = Frame(l, false, o.Skin); element.Margin = new Thickness(9, 4, 9, 4); frame.Children.Add(element); section.Children.Add(frame); }
                    else section.Children.Add(element);
                }
                catch (Exception e) { Program.Log(e); if (Program.Testing) throw; section.Children.Add(new TextBlock { Text = id + " !", ToolTip = e.Message }); }
            }
            if (section.Children.Count == 0) continue;
            section.Tag=id; section.Background=Brushes.Transparent;
            desired.Add(section);
        }
        foreach(var cell in desired)
            foreach(var handle in cell.Children.OfType<FrameworkElement>().Where(x=>x.Uid=="edit26").ToList())cell.Children.Remove(handle);
        if(side) foreach(var section in desired)
        {
            if(section.Children.Count==1 && section.Children[0] is FrameworkElement child && child is not System.Windows.Controls.Viewbox && !Equals(section.Tag,"NetSpeedTray"))
            {
                section.Children.Clear();
                section.Children.Add(new Viewbox { Child=child,StretchDirection=StretchDirection.DownOnly });
            }
            if(section.Children[0] is Viewbox box) box.MaxWidth=Math.Clamp(l.SideWidth,120,420)-14;
        }
        var order=side?l.SideOrder:l.ItemOrder;
        int Rank(StackPanel cell)
        {
            var key=(string)cell.Tag;
            int index=order.IndexOf(key);
            if(index>=0)return index;
            if(!side)return int.MaxValue;
            return order.Count+(key.Split(':')[0] switch{"Zegar"=>0,"Dyski"=>1,"NetSpeedTray"=>2,"Miejsca"=>3,"Grupy"=>4,_=>5});
        }
        var ordered=desired.OrderBy(Rank).ToArray();
        foreach(var old in Cells().Except(ordered).ToArray()) Row.Children.Remove(old);
        for(int i=0;i<ordered.Length;i++)
        {
            var cell=ordered[i];
            if(Row.Children[i]==cell) continue;
            if(cell.Parent==Row) Row.Children.Remove(cell);
            Row.Children.Insert(i,cell);
            cell.Orientation=Row.Orientation;
            if(side) cell.HorizontalAlignment=HorizontalAlignment.Center;
        }
        foreach(var cell in ordered)EditCell(cell,side);
        ConfigureRules();
        RefreshFloating?.Invoke();
    }
    Button GroupButton(FolderGroup group)
    {
        var btn = Shortcut(group.Name, "", true, group.IconPng, group.ShowName);
        Dress(btn,group.Size,group.Background,group.Ink,group.Font,group.States);
        ApplyTypeface(btn,group.Typeface);
        btn.Click += (_, _) => Show(btn, Group(group));
        var m = Menu();
        GroupCommands(m,group);
        Add(m, T("Właściwości grupy…","Group properties…"), () => Program.Edit(l, 4, b.Groups.IndexOf(group)));
        Add(m,UiText.Get("Odepnij menu na pulpit"),()=>FloatMenu(group));
        if(!l.Menu.Locked)Add(m, group.ShowName ? UiText.Get("Ukryj nazwę") : UiText.Get("Pokaż nazwę"), () =>
        {
            if(!Access.Check())return;
            b.Groups[b.Groups.IndexOf(group)] = group with { ShowName = !group.ShowName }; Program.SaveLater();
        });
        btn.ContextMenu = m;
        HoverGroup(btn,group);
        btn.Tag=group;
        PersonalButton(btn,new(){Name=group.Name,Label=group.ShowName,Image=group.IconPng,Font=group.Typeface,Size=group.Size>0?group.Size:b.FolderIconSize,Background=group.Background,Ink=group.Ink});
        return btn;
    }
    Button PinButton(FolderLink link)
    {
        bool dir = Directory.Exists(link.Path);
        if(link.Spacer>0)return new Button{
            Width=l.Edge%2!=0?Math.Clamp(link.Spacer,1,200):1,
            Height=l.Edge%2==0?Math.Clamp(link.Spacer,1,200):1,Opacity=0,Padding=new Thickness(0)};
        if(link.Divider)return new Button{Content=new Border{Background=Paint(Ink(l)),Width=l.Edge%2==0?64:1,Height=l.Edge%2==0?1:32},Padding=new Thickness(4),ToolTip=UiText.Get("Separator")};
        var btn = Shortcut(link.Name, link.Path, dir, link.IconPng, link.ViewMode==1 || b.ShowLabels && !link.IconOnly && link.ViewMode!=2);
        Dress(btn,link.Size,link.Background,link.Ink,link.Font,link.States);
        ApplyTypeface(btn,link.Typeface);
        ConfigureLink(btn,link);
        btn.Click += (_, _) => { if (link.Browse && dir) Show(btn, Folder(link.Path)); else Activate(btn,link); };
        
        var actions = Menu(); Add(actions, UiText.Get("Ustawienia skrótów…"), () => Program.Edit(l, 4));
        actions.Opened+=(_,_)=>{
            while(actions.Items.Count>2)actions.Items.RemoveAt(2);
            FileActions(actions,link,b.Pins,null);
        };
        btn.ContextMenu = actions;btn.Tag=link;
        PersonalButton(btn,new(){Name=link.Name,Label=link.ViewMode==1 || b.ShowLabels && !link.IconOnly && link.ViewMode!=2,Tip=link.Tip??"",Image=link.IconPng,Font=link.Typeface,Size=link.Size>0?link.Size:dir?b.FolderIconSize:b.ProgramIconSize,Background=link.Background,Ink=link.Ink});
        if(link.Browse && dir)btn.MouseEnter+=(_,_)=>{if(CanHover(btn))WatchButton(btn);};
        InstallStatus(btn,link);
        return btn;
    }
    IEnumerable<StackPanel> Cells() => Row.Children.OfType<StackPanel>();
    internal void Reorder(StackPanel source, int slot)
    {
        int old=Row.Children.IndexOf(source);
        if (slot>old) slot--;
        if (old==slot) return;
        Row.Children.RemoveAt(old);
        Row.Children.Insert(slot,source);
        var keys=Cells().Select(c=>(string)c.Tag).ToList();
        if(l.Edge%2==0){l.SideOrder=[..keys,..l.SideOrder.Except(keys)];return;}
        l.ItemOrder=[..keys,..l.ItemOrder.Except(keys)];
        b.Pins.Sort((a,z)=>keys.IndexOf("Skróty:"+a.BarId).CompareTo(keys.IndexOf("Skróty:"+z.BarId)));
        b.Groups.Sort((a,z)=>keys.IndexOf("Grupy:"+a.BarId).CompareTo(keys.IndexOf("Grupy:"+z.BarId)));
    }
    void EnableSorting(bool vertical)
    {
        StackPanel? source=null;
        Point start=default;
        int slot=0;
        var marker=new Border { Background=Brushes.DeepSkyBlue, IsHitTestVisible=false,
            Visibility=Visibility.Collapsed, HorizontalAlignment=HorizontalAlignment.Left, VerticalAlignment=VerticalAlignment.Top };
        var overlay=new Canvas { IsHitTestVisible=false }; overlay.Children.Add(marker); View.Children.Add(overlay);
        View.PreviewMouseLeftButtonDown += (_,e) =>
        {
            if(l.Menu.Locked || Program.Editing)return;
            start=e.GetPosition(View);
            source=Cells().FirstOrDefault(c=>new Rect(c.RenderSize).Contains(e.GetPosition(c)));
        };
        void End()
        {
            source=null;
            marker.Visibility=Visibility.Collapsed;
            View.Cursor=null;
            if(View.IsMouseCaptured) View.ReleaseMouseCapture();
        }
        View.LostMouseCapture += (_,e)=> { if(e.OriginalSource==View) End(); };
        View.PreviewMouseMove += (_,e)=>
        {
            if(source==null || e.LeftButton!=MouseButtonState.Pressed) return;
            if(!View.IsMouseCaptured)
            {
                if((e.GetPosition(View)-start).Length<6 || !View.CaptureMouse()) return;
                View.Cursor=Cursors.SizeAll;
            }
            e.Handled=true;
            var cells=Cells().Where(x=>x.Visibility==Visibility.Visible).ToArray();
            if(cells.Length==0)return;
            slot=cells.TakeWhile(c=>vertical ? e.GetPosition(c).Y>c.ActualHeight/2 : e.GetPosition(c).X>c.ActualWidth/2).Count();
            var target=cells[Math.Min(slot,cells.Length-1)];
            var p=target.TranslatePoint(slot==cells.Length ? new Point(target.ActualWidth,target.ActualHeight) : new Point(),View);
            slot=Row.Children.IndexOf(target)+(slot==cells.Length?1:0);
            marker.Width=vertical ? View.ActualWidth : 3;
            marker.Height=vertical ? 3 : View.ActualHeight;
            marker.Margin=new Thickness(vertical?0:p.X-1,vertical?p.Y-1:0,0,0);
            marker.Visibility=Visibility.Visible;
        };
        View.PreviewMouseLeftButtonUp += (_,e)=>
        {
            if(source!=null && View.IsMouseCaptured)
            {
                e.Handled=true;
                var cell=source;
                End();
                if(!Access.Check())return;
                Reorder(cell,slot);
                Program.Current.Save(Program.FileName);
            }
            source=null;
        };
    }
    public static FolderLink Link(string path) => new(Path.GetFileName(path) is { Length: > 0 } name ? name : path, path, Directory.Exists(path));
    Button Shortcut(string name, string path, bool dir, byte[]? image, bool label)
    {
        var box = new StackPanel { Orientation = Orientation.Horizontal };
        box.Children.Add(Icon(path, dir, Math.Clamp(dir ? b.FolderIconSize : b.ProgramIconSize, 16, 96), image, l.ShortcutArrows));
        if (label) box.Children.Add(new TextBlock { Text = name, Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, MaxWidth = 165, TextTrimming = TextTrimming.CharacterEllipsis });
        return new Button { Content = box, ToolTip = l.Tips ? name : null };
    }
    static readonly ControlTemplate Template = (ControlTemplate)XamlReader.Parse("""
    <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="ContextMenu">
        <Grid><ContentPresenter Content="{TemplateBinding Tag}"/><ScrollViewer VerticalScrollBarVisibility="Auto" Margin="{TemplateBinding Padding}"><ItemsPresenter/></ScrollViewer></Grid>
    </ControlTemplate>
    """);
    void Track(ContextMenu m) { m.Opened += (_, _) => menus++; m.Closed += (_, _) => menus = Math.Max(0, menus - 1); }
    ContextMenu Menu(string? title = null)
    {
        var m = new ContextMenu();
        ApplyMenu(m, title);
        return m;
    }
    void RefreshMenus(FrameworkElement element)
    {
        if(element.ContextMenu is { IsOpen:false } menu) ApplyMenu(menu,null,false);
        if(element is Panel panel)
            foreach(var child in panel.Children.OfType<FrameworkElement>()) RefreshMenus(child);
    }
    void ApplyMenu(ContextMenu menu, string? title, bool track=true)
    {
        menu.Template = Template;
        menu.StaysOpen=title!=null && !l.Menu.ClickOutside;
        if(track) menu.Opened+=(_,_)=>{
            if(!l.Menu.Fit)return;
            var work=Forms.Screen.FromPoint(Forms.Cursor.Position).WorkingArea;
            var dpi=VisualTreeHelper.GetDpi(menu);
            menu.MaxHeight=Math.Min(work.Height/dpi.DpiScaleY,Math.Clamp(l.Menu.Height,180,1800));
            menu.MaxWidth=work.Width/dpi.DpiScaleX;
        };
        menu.MinWidth = 215 + Side(title);
        menu.MaxHeight = Math.Clamp(l.Menu.Height,180,1800);
        menu.MinWidth = Math.Max(menu.MinWidth,Math.Clamp(l.Menu.Width,150,900));
        menu.Padding = MenuInsets(title);
        menu.Foreground = Paint(MenuInk(l));
        menu.Tag = MenuFrame(title, () => menu.IsOpen = false);
        foreach (var item in menu.Items.OfType<MenuItem>()) StyleEntry(item);
        if(track) Track(menu);
    }
    void StyleEntry(MenuItem item)
    {
        item.Background=Brushes.Transparent;
        item.Template = ItemTemplate;
        item.Resources["MF.Highlight"]=Paint(l.Highlight);
        if(l.WrapLabels)item.HeaderTemplate=Wrapping;
        item.MinHeight = Math.Max(24, l.MenuSize + Math.Clamp(l.Menu.Spacing,0,40));
        item.Loaded += AdjustPopup;
        item.FontFamily = new FontFamily(l.MenuFont);
        item.FontSize = Math.Clamp(l.MenuPoints, 7, 28) * 4 / 3;
        item.Foreground = Paint(MenuInk(l));
        if (item.HasItems)
        {
            StyleSubmenu(item, item.Header?.ToString() ?? "");
            foreach (var child in item.Items.OfType<MenuItem>()) StyleEntry(child);
        }
    }
    void Show(Button target, ContextMenu m)
    {
        m.PlacementTarget = target;
        m.Placement = l.Edge switch { 0 => PlacementMode.Right, 2 => PlacementMode.Left, 3 => PlacementMode.Top, _ => PlacementMode.Bottom };
        m.IsOpen = true;
    }
    MenuItem Add(ItemsControl m, string name, Action action)
    {
        var i = new StableMenuItem(l) { Header = name.Replace("_", "__") };
        StyleEntry(i);
        i.Click += (_, e) => { if (e.OriginalSource == i) Safe(action); };
        m.Items.Add(i); return i;
    }
    ContextMenu MainMenu()
    {
        var m = Menu(); EditCommands(m); if(Program.Editing)return m; WorkspaceCommands(m); Add(m, UiText.Get("Ustawienia…"), () => Program.Edit(l)); Add(m, UiText.Get("Skróty i grupy…"), () => Program.Edit(l, 4));
        Add(m, UiText.Get("Wtyczki…"), () => Program.Edit(l, 3)); m.Items.Add(new Separator()); Add(m, UiText.Get("Zamknij pasek"), Program.Quit); return m;
    }
    ContextMenu Places()
    {
        var m = Menu(l.PlacesName == "Miejsca" ? UiText.Get("Miejsca") : l.PlacesName); Add(m, UiText.Get("Ten komputer"), () => Open("shell:MyComputerFolder"));
        foreach (var f in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.MyPictures })
        {
            string path = Environment.GetFolderPath(f); if (path.Length > 0) Append(m, Link(path));
        }
        foreach (var d in DriveSpace.Read()) Append(m, new(d.Root, d.Root, true)); return m;
    }
    internal ContextMenu Group(FolderGroup g)
    {
        var look=l.ButtonLooks.GetValueOrDefault("g:"+g.BarId);
        var m = Menu(g.Name); Entries(m,g.Folders,g); Search(m,g);
        if(look!=null){
            void StyleRows(ItemsControl parent){
                foreach(var item in parent.Items.OfType<MenuItem>()){
                    if(look.MenuColor is int color)item.Foreground=Paint(color);
                    if(look.MenuPoints>0)item.FontSize=Math.Clamp(look.MenuPoints,7,28)*4d/3;
                    StyleRows(item);
                }
            }
            StyleRows(m);
        }
        if(!l.Menu.ClickOutside)Add(m,T("Zamknij menu","Close menu"),()=>m.IsOpen=false);
        if (m.Items.Count > 0) return m;
        Add(m, UiText.Get("Edytuj grupę…"), () => Program.Edit(l, 4, b.Groups.IndexOf(g))); return m;
    }
    ContextMenu Folder(string path) { var m = Menu(Path.GetFileName(path)); Populate(m, path); return m; }
    void Append(ItemsControl m, FolderLink link, bool imported = false, List<FolderLink>? source=null, Action? save=null)
    {
        MenuItem i = null!;
        i = Add(m, link.Name, () => {if(link.Children==null)Activate(i,link);});
        i.StaysOpenOnClick=l.Menu.KeepOpen;
        ConfigureLink(i,link);
        List<FolderLink>? loaded=null;
        List<FolderLink> ReadBranch()=>loaded??=TlbImport.Read(link.Path);
        if(source!=null)WireDrag(i,source,link,save,ReadBranch);
        if(link.Children!=null){AttachActions(i,link,source,save);i.Icon=Icon("",true,l.MenuSize,link.IconPng);return;}
        AttachActions(i,link,source,save);
        bool dir = Directory.Exists(link.Path); i.Icon = Icon(link.Path, dir, Math.Clamp(l.MenuSize, 16, 64), link.IconPng, l.ShortcutArrows);InstallStatus(i,link);
        if(SystemFolders.ContainsKey(link.Path))
        {
            StyleSubmenu(i,link.Name);i.Items.Add("…");
            i.SubmenuOpened+=(_,e)=>{if(e.OriginalSource==i && ActiveActions!=i)Safe(()=>ShellEntries(i,link.Path));};
            return;
        }
        if (!dir || !link.Browse) return;
        StyleSubmenu(i, link.Name);
        i.PreviewMouseDown += (_, e) => { if (link.MiddleAction==0 && e.ChangedButton == MouseButton.Middle) { e.Handled = true; Open(link.Path); } };
        i.Items.Add("…");
        i.SubmenuOpened += (_, e) => { if (e.OriginalSource == i && ActiveActions != i) { i.Items.Clear();
            if(link.Tlb && source!=null)
            {
                try
                {
                    var children=ReadBranch();
                    var persist=TlbImport.Localize(source,link,children,save);
                    foreach(var child in children)Append(i,child,true,children,persist);
                    if(children.Count==0)Add(i,UiText.Get("(puste podmenu)"),()=>{}).IsEnabled=false;
                }
                catch(Exception ex){Add(i,ex.Message,()=>{}).IsEnabled=false;}
            }
            else Populate(i, link.Path, imported: imported || link.Tlb); } };
    }
    void Populate(ItemsControl m, string path, int page = 0, bool imported = false)
    {
        if (!imported) { Add(m, UiText.Get("Otwórz w Eksploratorze"), () => Open(path)); m.Items.Add(new Separator()); }
        try
        {
            var items = imported ? TlbImport.Read(path).Skip(page * 40).Take(41).ToArray()
                : Directory.EnumerateFileSystemEntries(path).Skip(page * 40).Take(41).Select(Link).ToArray();
            if (items.Length == 0) Add(m, UiText.Get("(pusty folder)"), () => { }).IsEnabled = false;
            IEnumerable<FolderLink> entries = items.Take(40);
            if (!imported) entries = entries.OrderByDescending(x => x.Browse).ThenBy(x => x.Name);
            foreach (var entry in entries) Append(m, entry, imported);
            if (items.Length > 40)
            {
                var more = Add(m, UiText.Get("Dalej…"), () => { }); StyleSubmenu(more, UiText.Get("Dalej")); more.Items.Add("…");
                more.SubmenuOpened += (_, e) => { if (e.OriginalSource == more) { more.Items.Clear(); Populate(more, path, page + 1, imported); } };
            }
        }
        catch (Exception e) { Add(m, e.Message, () => { }).IsEnabled = false; }
    }
}












