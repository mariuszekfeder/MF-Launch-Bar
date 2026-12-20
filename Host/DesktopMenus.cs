using System.Windows.Controls.Primitives;
using System.Text;
using Microsoft.Win32;

sealed partial class Strip
{
    const string WindowsId="WindowsList", ToolsId="WindowsTools";
    delegate bool WindowVisitor(nint h,nint param);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visitor,nint param);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern nint GetWindow(nint h,uint cmd);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(nint h,StringBuilder title,int length);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyles(nint h,int index);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(nint h,int mode);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] static extern bool PostMessage(nint h,int msg,nint wp,nint lp);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h,nint order,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint h,[Out]int[] bounds);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h,int attr,out int value,int size);
    [StructLayout(LayoutKind.Sequential)] struct PreviewProperties
    {
        public int Flags,Left,Top,Right,Bottom,SourceLeft,SourceTop,SourceRight,SourceBottom;
        public byte Opacity;
        public int Visible,ClientOnly;
    }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(nint destination,nint source,out nint thumbnail);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(nint thumbnail,ref PreviewProperties properties);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(nint thumbnail);
    void BindDesktopButton(Button button,string id)
    {
        button.Tag=id;
        
        button.Click+=(_,_)=>Safe(()=>Show(button,id==WindowsId?WindowsMenu():ToolsMenu()));
        var options=Menu();
        Add(options,T("Ustawienia wtyczek MF Launch Bar…","MF Launch Bar widget settings…"),()=>Program.Edit(l,3));
        button.ContextMenu=options;
        PersonalButton(button,new(){Name=id==WindowsId?T("Otwarte okna","Open windows"):T("Narzędzia Windows","Windows tools"),Size=22},id==WindowsId?"▣":"⚒");
        if(id==WindowsId)WindowCount(button);
    }

    void AttachWindowPreview(MenuItem node,nint handle)
    {
        nint thumbnail=0;
        Border? slot=null;
        Rect last=Rect.Empty;
        void Release()
        {
            if(slot!=null)slot.LayoutUpdated-=Position;
            if(thumbnail!=0)DwmUnregisterThumbnail(thumbnail);
            thumbnail=0;
            last=Rect.Empty;
            slot=null;
        }
        void Position(object? sender,EventArgs e)
        {
            if(slot==null || !slot.IsVisible || slot.ActualHeight<1 ||
               PresentationSource.FromVisual(slot) is not HwndSource source)return;
            var bounds=slot.TransformToAncestor(source.RootVisual).TransformBounds(new Rect(slot.RenderSize));
            var px=new MatrixTransform(source.CompositionTarget.TransformToDevice).TransformBounds(bounds);
            if(px==last)return;
            last=px;
            var props=new PreviewProperties{Flags=9,Left=(int)Math.Ceiling(px.Left),Top=(int)Math.Ceiling(px.Top),
                Right=(int)Math.Floor(px.Right),Bottom=(int)Math.Floor(px.Bottom),Visible=1};
            if(DwmUpdateThumbnailProperties(thumbnail,ref props)!=0)
            {
                slot.Visibility=Visibility.Collapsed;
                Release();
            }
        }
        if(l.Desktop.Position==3)return;
        node.Loaded+=(_,_)=>{
            if(node.Template.FindName("PreviewSlot",node) is not Border pane || pane.Tag!=null)return;
            pane.Tag=handle;
            var dock=l.Desktop.Position switch{1=>Dock.Left,2=>Dock.Right,_=>Dock.Top};
            DockPanel.SetDock(pane,dock);
            pane.Width=Math.Clamp(l.Desktop.Width,120,420);
            pane.Height=Math.Min(pane.Width*0.6,Math.Max(60,l.Menu.Height-108));
            pane.Margin=dock==Dock.Top?new Thickness(0,0,0,8):new Thickness(5,0,5,0);
            pane.Loaded+=(_,_)=>{
                Release();
                if(PresentationSource.FromVisual(pane) is not HwndSource source ||
                   DwmRegisterThumbnail(source.Handle,handle,out thumbnail)!=0)
                {pane.Visibility=Visibility.Collapsed;return;}
                slot=pane;
                pane.Visibility=Visibility.Visible;
                pane.LayoutUpdated+=Position;
                Position(null,EventArgs.Empty);
            };
            pane.Unloaded+=(_,_)=>Release();
        };
        node.Unloaded+=(_,_)=>Release();
    }

    static List<(string name,string title,nint h,int pid)> WindowRows()
    {
        var titles=new StringBuilder(1024);
        var windows=new List<(string name,string title,nint h,int pid)>();
        EnumWindows((h,_)=>{
            if(!IsWindowVisible(h)||GetWindow(h,4)!=0||(GetStyles(h,-20)&128)!=0 ||
                GetWindowText(h,titles,titles.Capacity)==0||DwmGetWindowAttribute(h,14,out var cloaked,4)==0 && cloaked!=0)return true;
            GetWindowThreadProcessId(h,out int pid);
            if(pid==Environment.ProcessId || titles.ToString()=="Program Manager")return true;
            try{using var p=Process.GetProcessById(pid); windows.Add((p.ProcessName,titles.ToString(),h,pid));}
            catch(Exception e) when(e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){}
            return true;
        },0);
        return windows;
    }
    internal ContextMenu WindowsMenu()
    {
        var menu=Menu(T("Otwarte okna","Open windows"));
        var windows=WindowRows();
        var active=GetForegroundWindow();
        bool separated=false;
        foreach(var app in windows.GroupBy(w=>(name:w.name,min:l.Desktop.Separate && IsIconic(w.h))).OrderBy(g=>g.Key.min).ThenBy(g=>g.Key.name))
        {
            if(app.Key.min && !separated){separated=true;Add(menu,T("Zminimalizowane","Minimized"),()=>{}).IsEnabled=false;}
            ItemsControl owner=app.Count()>1?Sub(menu,app.Key.name+" ("+app.Count()+")"):menu;
            foreach(var (name,title,h,pid) in app)
            {
                var node=Sub(owner,name+" · "+(title.Length>50?title[..49]+"…":title));
                node.ToolTip=title;
                if(active==h){node.Header="● "+node.Header;node.FontWeight=FontWeights.Bold;}
                var path=ImagePath(pid);
                if(path!=null){
                    node.Icon=Icon(path,false,l.MenuSize);
                    if(!l.Menu.Locked && b.Groups.Count>0){
                        var pin=Sub(node,T("Przypnij program do grupy","Pin application to group"));
                        foreach(var group in b.Groups)Add(pin,group.Name,()=>{
                            if(!Access.Check() || !File.Exists(path))return;
                            if(!group.Folders.Any(f=>string.Equals(TargetPath(f.Path),path,StringComparison.OrdinalIgnoreCase))){
                                group.Folders.Add(NewLink(path));Program.SaveLater();
                            }
                        });
                    }
                }
                AttachWindowPreview(node,h);
                void Command(string caption,Action action)=>Add(node,caption,()=>{
                    GetWindowThreadProcessId(h,out int current);
                    if(current==pid)action();
                });
                Command(T("Przełącz do okna","Switch to window"),()=>{if(IsIconic(h))ShowWindowAsync(h,9);SetForegroundWindow(h);});
                Command(T("Minimalizuj","Minimize"),()=>ShowWindowAsync(h,6));
                Command(T("Maksymalizuj","Maximize"),()=>ShowWindowAsync(h,3));
                Command(T("Przywróć","Restore"),()=>ShowWindowAsync(h,9));
                bool top=(GetStyles(h,-20)&8)!=0;
                Command(T("Zawsze na wierzchu","Always on top")+(top?" ✓":""),()=>SetWindowPos(h,top?-2:-1,0,0,0,0,0x13));
                foreach(var screen in Forms.Screen.AllScreens.Where(s=>s.DeviceName!=Forms.Screen.FromHandle(h).DeviceName))
                    Command(T("Przenieś na ","Move to ")+screen.DeviceName,()=>{
                        var area=screen.WorkingArea;
                        ShowWindowAsync(h,9);
                        var r=new int[4];
                        if(GetWindowRect(h,r))SetWindowPos(h,0,area.Left,area.Top,Math.Min(area.Width,r[2]-r[0]),Math.Min(area.Height,r[3]-r[1]),0x14);
                    });
                Command(T("Zamknij okno","Close window"),()=>{if(ConfirmAction(T("Zamknąć okno?","Close this window?")+"\n"+title))PostMessage(h,0x10,0,0);});
            }
            if(app.Count()>1)Add(owner,T("Zamknij wszystkie okna aplikacji…","Close all application windows…"),()=>{
                if(!ConfirmAction(T("Zamknąć wszystkie widoczne okna aplikacji ","Close all listed windows of ")+app.Key.name+"?"))return;
                foreach(var window in app)
                {
                    GetWindowThreadProcessId(window.h,out int actual);
                    if(actual==window.pid)PostMessage(window.h,0x10,0,0);
                }
            });
        }
        if(windows.Count==0)Add(menu,T("Brak okien","No windows"),()=>{}).IsEnabled=false;
        return menu;
    }

    internal static readonly (string pl,string en,string cmd)[] Tools=[
        ("Menedżer zadań","Task Manager","taskmgr.exe"),("Menedżer urządzeń","Device Manager","devmgmt.msc"),
        ("Zarządzanie dyskami","Disk Management","diskmgmt.msc"),("Usługi","Services","services.msc"),
        ("Edytor rejestru","Registry Editor","regedit.exe"),("Podgląd zdarzeń","Event Viewer","eventvwr.msc"),
        ("Harmonogram zadań","Task Scheduler","taskschd.msc"),("Panel sterowania","Control Panel","control.exe"),
        ("Ustawienia Windows","Windows Settings","ms-settings:"),("Połączenia sieciowe","Network Connections","ncpa.cpl"),
        ("Zainstalowane aplikacje","Installed apps","ms-settings:appsfeatures"),("Opcje zasilania","Power Options","powercfg.cpl"),
        ("Windows Update","Windows Update","ms-settings:windowsupdate"),("Terminal","Terminal","wt.exe"),
        ("PowerShell","PowerShell","WindowsPowerShell\\v1.0\\powershell.exe"),("Informacje o systemie","System Information","msinfo32.exe")];
    internal ContextMenu ToolsMenu()
    {
        var menu=Menu(T("Narzędzia Windows","Windows tools"));
        foreach(var (pl,en,cmd) in Tools.Where(t=>!l.Menu.HiddenTools.Contains(t.cmd)).OrderBy(t=>t.cmd=="ms-settings:"))
        {
            string target=cmd.StartsWith("ms-settings:")?cmd:cmd=="regedit.exe"?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),cmd):
                cmd=="wt.exe"?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Microsoft","WindowsApps",cmd):Path.Combine(Environment.SystemDirectory,cmd);
            var row=Add(menu,T(pl,en),()=>Open(target));
            row.IsEnabled=target.StartsWith("ms-settings:")||File.Exists(target);
        }
        if(menu.Items.Count==0)Add(menu,T("Brak wybranych narzędzi","No tools selected"),()=>{}).IsEnabled=false;
        return menu;
    }

    void BindDriveMenu(FrameworkElement panel)
    {
        Button? Find(MouseEventArgs e)
        {
            DependencyObject? node=e.OriginalSource as DependencyObject;
            while(node is Visual && node!=panel)
            {
                if(node is Button {Tag:DriveSpace} button)return button;
                node=VisualTreeHelper.GetParent(node);
            }
            return null;
        }
        panel.PreviewMouseRightButtonUp+=(_,e)=>{
            if(l.Menu.DriveMenu && !Program.Editing && Find(e) is Button {Tag:DriveSpace drive} btn)
            { e.Handled=true;Show(btn,DriveMenu(drive)); }
        };
        panel.MouseMove+=(_,e)=>{
            if(l.Menu.DriveMenu && l.Menu.DriveHover && Find(e) is Button btn)WatchButton(btn);
        };
    }
    internal ContextMenu DriveMenu(DriveSpace d)
    {
        string root=d.Root;
        var info=new DriveInfo(root);
        var menu=Menu(root);
        void Stat(string label,string value)=>Add(menu,label+"   "+value,()=>{}).IsEnabled=false;
        string Size(long bytes)=>$"{bytes/1073741824d:N1} GiB";
        Stat(T("Wolne","Free"),Size(d.Free));Stat(T("Zajęte","Used"),Size(d.Total-d.Free));Stat(T("Pojemność","Capacity"),Size(d.Total));
        try{Stat(info.VolumeLabel,info.DriveFormat);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
        Add(menu,T("Otwórz dysk","Open drive"),()=>Open(root));
        var browse=Sub(menu,T("Przeglądaj zawartość","Browse drive"));
        browse.Items.Add("…");
        browse.SubmenuOpened+=(_,e)=>{if(e.OriginalSource==browse){browse.Items.Clear();Populate(browse,root);}};
        var favorites=Sub(menu,T("Ulubione foldery","Favorite folders"));
        foreach(var folder in l.Menu.Favorites.Where(f=>f.StartsWith(root,StringComparison.OrdinalIgnoreCase)))
        {
            var link=Sub(favorites,folder);
            Add(link,Get("Otwórz"),()=>Open(folder));
            Add(link,T("Usuń z ulubionych","Remove from favorites"),()=>Modify(()=>l.Menu.Favorites.Remove(folder)));
        }
        Add(favorites,T("Dodaj folder…","Add folder…"),()=>{
            var pick=new OpenFolderDialog{InitialDirectory=root};
            if(pick.ShowDialog()!=true)return;
            if(!pick.FolderName.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new IOException(T("Wybierz folder na tym dysku.","Choose a folder on this drive."));
            if(!l.Menu.Favorites.Contains(pick.FolderName,StringComparer.OrdinalIgnoreCase))Modify(()=>l.Menu.Favorites.Add(pick.FolderName));
        }).IsEnabled=!l.Menu.Locked;
        Add(menu,T("Wyszukaj na dysku…","Search drive…"),()=>{
            if(Ask(T("Szukany tekst","Search text")) is string q)Open("search-ms:query="+Uri.EscapeDataString(q)+"&crumb=location:"+Uri.EscapeDataString(root));
        });
        Add(menu,T("Analiza zajętości w Windows","Storage usage in Windows"),()=>Open("ms-settings:storagesense"));
        Add(menu,T("Właściwości dysku","Drive properties"),()=>{
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
            try{shell.NameSpace(root).Self.InvokeVerb("properties");}finally{Marshal.ReleaseComObject(shell);}
        });
        Add(menu,Get("Ustawienia dysków…"),()=>Program.Edit(l,6));
        return menu;
    }
}


