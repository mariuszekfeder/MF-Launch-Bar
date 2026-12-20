using System.Windows.Media.Animation;
using System.Windows.Controls.Primitives;
sealed class BarWindow : Window
{
    Layout l;
    bool hotkey;
    Strip strip;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(160) };
    nint hwnd;
    bool registered, hidden, queued, closing, placed;
    long seen = Environment.TickCount64;
    Rect reserved;
    static readonly int taskbar = RegisterWindowMessage("TaskbarCreated");
    [StructLayout(LayoutKind.Sequential)] struct Data { public int size; public nint handle; public int callback, edge, x, y, right, bottom; public nint param; }
    [DllImport("shell32.dll")] static extern nuint SHAppBarMessage(uint op, ref Data d);
    [DllImport("user32.dll")] static extern int RegisterWindowMessage(string name);
    [DllImport("user32.dll", EntryPoint="GetWindowRect")] static extern bool ReadBounds(nint h, [Out] int[] rect);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h, nint order, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(nint h, int id, uint mod, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(nint h, int id);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint hwnd);
    Data Info() => new() { size = Marshal.SizeOf<Data>(), handle = hwnd, callback = 0x8001, edge = l.Edge };
    public BarWindow(Layout layout, bool keys)
    {
        l = layout; hotkey = keys;
        Title = "MF Launch Bar · " + l.Name;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false; Topmost = l.Bar.AlwaysOnTop || l.Bar.AutoHide;
        ShowActivated = false; UseLayoutRounding = true;
        Background = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        Width = 1; Height = 1; Opacity = 0;
        var screen = Monitor().Bounds; Left = screen.Left; Top = screen.Top;
        strip = new Strip(l, false);
        Content = strip.View;
        AddGrip(false);
        AddGrip(true);
        strip.Row.SizeChanged += (_, _) => Queue();
        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(hwnd).AddHook(Hook);
            if(l.Acrylic) Blur.Apply(hwnd,true);
            if (hotkey && !RegisterHotKey(hwnd, 1, 3, 0x50)) Program.Notify(UiText.Get("Skrót Ctrl+Alt+P jest zajęty."));
        };
        Loaded += (_, _) =>
        {
            Place(); Opacity = Program.Testing ? 0 : 1;
            if (!Program.Testing && l.Animate) BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)) { FillBehavior = FillBehavior.Stop });
            if (l.Bar.AutoHide) timer.Start();
        };
        timer.Tick += (_, _) =>
        {
            var cursor=Forms.Cursor.Position; var local=PointFromScreen(new Point(cursor.X,cursor.Y)); if (new Rect(RenderSize).Contains(local) || IsMouseOver || strip.Busy || Mouse.Captured != null || !IsEnabled) seen = Environment.TickCount64;
            bool next = Environment.TickCount64 - seen > l.Delay;
            if (hidden != next) { hidden = next; Place(); }
        };
        Closing += (_, _) =>
        {
            closing = true; timer.Stop(); strip.Dispose();
            if (hotkey) UnregisterHotKey(hwnd, 1);
            if (registered) { var d = Info(); SHAppBarMessage(1, ref d); }
        };
    }
    internal bool KeysEnabled => hotkey;
    internal Layout Layout => l;
    internal void Update(Layout next,bool keys)
    {
        if(keys!=hotkey)
        {
            if(hotkey) UnregisterHotKey(hwnd,1);
            hotkey=keys;
            if(keys && !RegisterHotKey(hwnd,1,3,0x50)) Program.Notify(UiText.Get("Skrót Ctrl+Alt+P jest zajęty."));
        }
        bool axisChanged=l.Edge%2!=next.Edge%2;
        bool reDock=l.Edge!=next.Edge || l.Bar.ScreenName!=next.Bar.ScreenName;
        if(registered && (reDock || !next.Bar.ReserveSpace || next.Bar.AutoHide))
        {
            var d=Info();
            SHAppBarMessage(1,ref d);
            registered=placed=false;
        }
        if(l.Acrylic!=next.Acrylic)Blur.Apply(hwnd,next.Acrylic);
        l=next;
        Title="MF Launch Bar · "+l.Name;
        Topmost=l.Bar.AlwaysOnTop || l.Bar.AutoHide;
        if(axisChanged)
        {
            strip.Dispose();
            strip=new Strip(l,false);
            Content=strip.View;
            AddGrip(false); AddGrip(true);
            strip.Row.SizeChanged+=(_,_)=>Queue();
        }
        else strip.Update(next);
        if(!l.Bar.AutoHide) { timer.Stop(); hidden=false; }
        else if(!timer.IsEnabled) { seen=Environment.TickCount64; timer.Start(); }
        Place();
    }
    Forms.Screen Monitor() => Forms.Screen.AllScreens.FirstOrDefault(x => x.DeviceName == l.Bar.ScreenName) ?? Forms.Screen.PrimaryScreen!;
    nint Hook(nint h, int msg, nint wp, nint lp, ref bool handled)
    {
        if (msg == 0x312 && wp == 1) Dispatcher.InvokeAsync(() => Program.Edit(l));
        if (msg == taskbar && taskbar != 0) { registered = false; placed = false; Queue(); }
        if ((msg == 0x8001 && wp == 1) || msg is 0x7e or 0x2e0 or 0x1a) Queue();
        return 0;
    }
    void Queue()
    {
        if (queued || closing || !IsLoaded) return;
        queued = true; Dispatcher.InvokeAsync(() => { queued = false; if (!closing) Place(); }, DispatcherPriority.Background);
    }
    int LengthSetting {get=>l.Edge%2==0?l.SideLength:l.MinLength; set{if(l.Edge%2==0)l.SideLength=value;else l.MinLength=value;}}
    void AddGrip(bool end)
    {
        bool vertical=l.Edge%2==0;
        var grip=new Thumb {
            Cursor=vertical ? Cursors.SizeNS : Cursors.SizeWE,
            ToolTip=UiText.Get("Przeciągnij, aby zmienić długość. Kliknij dwukrotnie, aby dopasować."),
            Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Thumb">
                  <Border Background="Transparent"/>
                </ControlTemplate>
                """)
        };
        if(vertical) { grip.Height=7; grip.VerticalAlignment=end ? VerticalAlignment.Bottom : VerticalAlignment.Top; }
        else { grip.Width=7; grip.HorizontalAlignment=end ? HorizontalAlignment.Right : HorizontalAlignment.Left; }
        double start=0, initial=0;
        double Axis()=>vertical ? Forms.Cursor.Position.Y : Forms.Cursor.Position.X;
        grip.PreviewMouseLeftButtonDown+=(_,e)=>{if(l.Menu.Locked || Access.Locked && !Access.Check())e.Handled=true;};
        grip.DragStarted+=(_,_)=>{ start=Axis(); initial=vertical ? ActualHeight : ActualWidth; };
        grip.DragDelta+=(_,_)=>{
            if(l.Menu.Locked)return;
            double move=(Axis()-start)*(end?1:-1)*(l.Bar.Alignment==1?2:1)*96/Math.Max(96u,GetDpiForWindow(hwnd));
            var bounds=Monitor().Bounds;
            int limit=(int)((vertical?bounds.Height:bounds.Width)*96d/GetDpiForWindow(hwnd));
            LengthSetting=Math.Clamp((int)Math.Round(initial+move),0,limit);
            Queue();
        };
        grip.DragCompleted+=(_,_)=>Program.SaveLayout();
        grip.PreviewMouseDoubleClick+=(_,e)=>{e.Handled=true; if(l.Menu.Locked)return; LengthSetting=0; Queue(); Program.SaveLayout();};
        strip.View.Children.Add(grip);
    }
    void Place()
    {
        var scr = Monitor();
        var area = scr.WorkingArea;
        double scale = Math.Max(1, GetDpiForWindow(hwnd) / 96d);
        // Measure the content, independent of the previous window and scroll viewport.
        // DesiredSize already includes the skin margins. Keep the side width constraint.
        bool vertical = l.Edge % 2 == 0;
        strip.Row.Measure(new Size(vertical ? Math.Clamp(l.SideWidth,120,420) : double.PositiveInfinity,
                                   double.PositiveInfinity));
        var size = strip.Row.DesiredSize;
        double length=Math.Clamp(LengthSetting,0,16384);
        if(vertical) { size.Height=Math.Max(length,size.Height); size.Width=Math.Clamp(l.SideWidth,120,420); }
        else size.Width=Math.Max(length,size.Width);
        int w = Math.Min(scr.Bounds.Width, (int)Math.Ceiling(size.Width * scale));
        int h = Math.Min(scr.Bounds.Height, (int)Math.Ceiling(size.Height * scale));
        if (l.Bar.ReserveSpace && !l.Bar.AutoHide && !Program.Testing)
        {
            var d = Info();
            if (!registered) registered = SHAppBarMessage(0, ref d) != 0;
            if (registered)
            {
                var r = scr.Bounds;
                (d.x, d.y, d.right, d.bottom) = (r.Left, r.Top, r.Right, r.Bottom);
                void Fit(ref Data a)
                {
                    switch (l.Edge)
                    {
                        case 0: a.right = a.x + w; break;
                        case 1: a.bottom = a.y + h; break;
                        case 2: a.x = a.right - w; break;
                        case 3: a.y = a.bottom - h; break;
                    }
                }
                Fit(ref d); SHAppBarMessage(2, ref d); Fit(ref d);
                var request = new Rect(d.x, d.y, Math.Max(1, d.right - d.x), Math.Max(1, d.bottom - d.y));
                if (!placed || reserved != request)
                {
                    SHAppBarMessage(3, ref d); placed = true; reserved = request;
                }
                area = System.Drawing.Rectangle.FromLTRB(d.x, d.y, d.right, d.bottom);
            }
        }
        w = Math.Clamp(w, 1, Math.Max(1, area.Width)); h = Math.Clamp(h, 1, Math.Max(1, area.Height));
        double f = Math.Clamp(l.Bar.Alignment, 0, 2) / 2d;
        int x = vertical ? (l.Edge == 0 ? area.Left : area.Right - w) : area.Left + (int)((area.Width - w) * f);
        int y = !vertical ? (l.Edge == 1 ? area.Top : area.Bottom - h) : area.Top + (int)((area.Height - h) * f);
        if (hidden)
        {
            int tag=Math.Clamp(l.TagSize,4,24);
            if (vertical) { if (l.Edge == 2) x += w - tag; w = tag; }
            else { if (l.Edge == 3) y += h - tag; h = tag; }
        }
        strip.TagView.Visibility=hidden?Visibility.Visible:Visibility.Collapsed;
        if (Program.Testing) x = -16000;
        var current = new int[4];
        if (ReadBounds(hwnd, current) && current[0] == x && current[1] == y &&
            current[2] == x + w && current[3] == y + h) return;
        SetWindowPos(hwnd, 0, x, y, w, h, 0x14);
    }
}




