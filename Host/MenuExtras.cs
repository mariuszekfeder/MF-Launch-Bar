using System.Windows.Controls.Primitives;

sealed partial class Strip
{
    internal static readonly Dictionary<string,string> SystemFolders=new(){
        ["shell:ControlPanelFolder"]="Panel sterowania",["shell:PrintersFolder"]="Drukarki",
        ["shell:NetworkPlacesFolder"]="Sieć",["shell:MyComputerFolder"]="Ten komputer"
    };
    void WorkspaceCommands(ContextMenu menu)
    {
        var undo=Add(menu,T("Cofnij ostatnią zmianę","Undo last change"),Program.Undo);
        var profiles=Sub(menu,T("Przełącz profil","Switch profile"));
        menu.Opened+=(_,_)=>{
            undo.IsEnabled=Program.CanUndo;
            profiles.Items.Clear();
            var folder=Path.Combine(Program.Home,"Profile");
            if(Directory.Exists(folder))
            foreach(var file in Directory.EnumerateFiles(folder,"*.json"))
                Add(profiles,Path.GetFileNameWithoutExtension(file),()=>{
                    if(!Access.Check() || !ConfirmAction(T("Wczytać profil? ","Load profile? ")+Path.GetFileName(file)))return;
                    Program.Commit(Profile.Read(file));
                });
            Add(profiles,Get("Profile i kopie zapasowe"),()=>Program.Edit(l,7));
        };
        Add(menu,T("Konserwacja skrótów","Shortcut maintenance"),()=>Program.Edit(l,11));
        Add(menu,T("Menu kontekstowe","Context menu"),()=>Program.Edit(l,10));
    }
    void Search(ContextMenu menu,FolderGroup group)
    {
        if(!l.Menu.Search)return;
        menu.IsTextSearchEnabled=false;
        string query="";
        object[]? old=null;
        void Filter()
        {
            old??=menu.Items.Cast<object>().ToArray();
            menu.Items.Clear();
            if(query.Length==0)
            {
                foreach(var entry in old)menu.Items.Add(entry);
                return;
            }
            Add(menu,"×   "+query,()=>{query="";Filter();}).StaysOpenOnClick=true;
            void Find(List<FolderLink> list,string prefix,Action? persist,int depth)
            {
                if(depth>10)return;
                foreach(var entry in list)
                {
                    if(entry.Divider || !Matches(entry.Apps,activeApp,Running))continue;
                    if(entry.Children!=null)Find(entry.Children,prefix+entry.Name+" › ",persist,depth+1);
                    else if(entry.Tlb && entry.Browse)
                    {
                        try
                        {
                            var children=TlbImport.Read(entry.Path);
                            Find(children,prefix+entry.Name+" › ",TlbImport.Localize(list,entry,children,persist),depth+1);
                        }
                        catch(IOException){} catch(UnauthorizedAccessException){}
                    }
                    else if(entry.Name.Contains(query,StringComparison.CurrentCultureIgnoreCase))
                    {
                        Append(menu,entry,source:list,save:persist);
                        ((MenuItem)menu.Items[menu.Items.Count-1]).Header=prefix+entry.Name;
                    }
                    if(menu.Items.Count>=100)return;
                }
            }
            Find(group.Folders,"",null,0);
            if(menu.Items.Count==1)Add(menu,T("Brak wyników","No results"),()=>{}).IsEnabled=false;
        }
        menu.PreviewTextInput+=(_,e)=>{
            if(string.IsNullOrEmpty(e.Text)||e.Text.Any(char.IsControl)||ActiveActions!=null)return;
            e.Handled=true;
            query+=e.Text;
            Filter();
        };
        menu.PreviewKeyDown+=(_,e)=>{
            if(query.Length==0 || ActiveActions!=null || e.Key is not (Key.Back or Key.Escape))return;
            query=e.Key==Key.Back?query[..^1]:"";
            e.Handled=true;
            Filter();
        };
    }

    [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        void GetImage(System.Drawing.Size size,uint flags,out nint bitmap);
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int SHCreateItemFromParsingName(string path,nint context,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IShellItemImageFactory factory);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(nint handle);
    static readonly System.Threading.SemaphoreSlim thumbnailSlots=new(2);
    static void Thumbnail(MenuItem item,FolderLink link)
    {
        if(item.Icon is not Image image || link.Browse || !File.Exists(link.Path))return;
        image.Width=image.Height=link.Size>0?link.Size:64;
        image.Loaded+=async (_,_)=>{
            await thumbnailSlots.WaitAsync();
            try
            {
                if(!image.IsLoaded)return;
                var result=await System.Threading.Tasks.Task.Run(()=>{
                    var guid=typeof(IShellItemImageFactory).GUID;
                    if(SHCreateItemFromParsingName(link.Path,0,ref guid,out var factory)<0)return null;
                    nint handle=0;
                    try
                    {
                        factory.GetImage(new System.Drawing.Size(128,128),8,out handle);
                        var bitmap=Imaging.CreateBitmapSourceFromHBitmap(handle,0,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                        bitmap.Freeze();return bitmap;
                    }
                    finally{if(handle!=0)DeleteObject(handle);Marshal.ReleaseComObject(factory);}
                });
                if(result!=null)image.Source=result;
            }
            catch(Exception ex) when(ex is COMException or ArgumentException or IOException or InvalidOperationException or UnauthorizedAccessException){}
            finally{thumbnailSlots.Release();}
        };
    }
    void DockMenu(Window window,TextBlock handle,DockPanel caption)
    {
        var hide=new CheckBox{Content=T("Autoukrywanie","Auto-hide"),Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6)};
        caption.Children.Add(hide);
        int edge=-1;
        double left=0,top=0;
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(Math.Clamp(l.Delay,300,8000))};
        void Reveal()
        {
            timer.Stop();
            if(edge<0)return;
            window.Left=left;window.Top=top;
        }
        handle.ToolTip=T("Przeciągnij tytuł do krawędzi ekranu","Drag title to a screen edge");
        handle.MouseLeftButtonDown+=(_,_)=>{
            Reveal();edge=-1;
            window.DragMove();
            var dpi=VisualTreeHelper.GetDpi(window);
            var area=Forms.Screen.FromHandle(new WindowInteropHelper(window).Handle).WorkingArea;
            double x=area.Left/dpi.DpiScaleX,y=area.Top/dpi.DpiScaleY;
            double right=Math.Max(x,area.Right/dpi.DpiScaleX-window.ActualWidth);
            double bottom=Math.Max(y,area.Bottom/dpi.DpiScaleY-window.ActualHeight);
            left=Math.Clamp(window.Left,x,right);top=Math.Clamp(window.Top,y,bottom);
            if(left-x<24){edge=0;left=x;}
            else if(right-left<24){edge=2;left=right;}
            else if(top-y<24){edge=1;top=y;}
            else if(bottom-top<24){edge=3;top=bottom;}
            Reveal();
        };
        hide.Unchecked+=(_,_)=>Reveal();
        window.MouseEnter+=(_,_)=>Reveal();
        window.MouseLeave+=(_,_)=>{if(edge>=0 && hide.IsChecked==true)timer.Start();};
        window.Closed+=(_,_)=>timer.Stop();
        timer.Tick+=(_,_)=>{
            if(Mouse.Captured!=null || Busy)return;
            timer.Stop();
            if(window.IsMouseOver||edge<0||hide.IsChecked!=true)return;
            window.Left=left+(edge==0?-1:edge==2?1:0)*(window.ActualWidth-8);
            window.Top=top+(edge==1?-1:edge==3?1:0)*(window.ActualHeight-8);
        };
    }
}
