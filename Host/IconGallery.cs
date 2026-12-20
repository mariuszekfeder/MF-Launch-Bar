using Microsoft.Win32;
static class IconGallery
{
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern uint ExtractIconEx(string file,int index,nint[]? big,nint[]? small,uint count);
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
    static string History=>Path.Combine(Program.Home,"Ustawienia","biblioteka-ikon.json");
    public record Entry(string Name,byte[] Data,bool Favorite);
    internal static byte[]? Resource(string path,int index)
    {
        nint[] handles=new nint[1];
        try{
            if(ExtractIconEx(path,index,handles,null,1)!=1 || handles[0]==0)return null;
            return Encode(Imaging.CreateBitmapSourceFromHIcon(handles[0],Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions()));
        }finally{if(handles[0]!=0)DestroyIcon(handles[0]);}
    }
    static byte[] Encode(BitmapSource src){
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(src));
        using var buffer=new MemoryStream();encoder.Save(buffer);return buffer.ToArray();
    }
    internal static List<Entry> ReadHistory()=>File.Exists(History)?JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(History))??[]:[];

    public static byte[]? Pick()
    {
        Directory.CreateDirectory(MyIcons.Folder);
        var history=ReadHistory();
        var favorites=history.Where(x=>x.Favorite).Select(e=>MyIcons.Id(e.Data)).ToHashSet();
        var body=new DockPanel{Margin=new Thickness(14)};
        var win=new Window{Title=T("Biblioteka ikon","Icon library"),Width=800,Height=570,MinWidth=560,MinHeight=420,Content=body,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);body.Children.Add(top);
        var tabs=new ComboBox();
        foreach(var label in new[]{"MF Launch Bar",T("Moje ikony","My icons"),T("Ulubione","Favorites"),T("Ostatnio używane","Recent"),T("Ikony Windows","Windows icons"),T("Ikony programów","Program icons")})tabs.Items.Add(label);
        top.Children.Add(tabs);
        var query=new TextBox{Margin=new Thickness(0,6,0,6)};
        top.Children.Add(new TextBlock{Text=T("Szukaj po nazwie lub numerze","Search by name or number")});top.Children.Add(query);
        var actions=new WrapPanel();
        top.Children.Add(actions);
        var foot=new WrapPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,10,0,0)};
        DockPanel.SetDock(foot,Dock.Bottom);body.Children.Add(foot);
        var grid=new WrapPanel();
        var scroll=new ScrollViewer{Content=grid};body.Children.Add(scroll);
        int page=0;
        Entry? selected=null;
        string? selectedFile=null;
        var stars=new List<(string id,TextBlock star)>();
        string? file=null;
        var preview=new StackPanel{Orientation=Orientation.Horizontal,Width=135};
        foot.Children.Add(preview);
        var favorite=Btn("",()=>{});
        var ok=Btn("OK",Accept);
        var remove=Btn(T("Usuń z Moich ikon…","Remove from My icons…"),()=>{});
        favorite.Click+=(_,_)=>Safe(()=>{Save(true);if(tabs.SelectedIndex==2)Render();else Refresh();});
        remove.Click+=(_,_)=>Safe(()=>{
            if(selectedFile==null || selected==null || tabs.SelectedIndex!=1)return;
            string path=selectedFile;
            byte[] data=selected.Data;
            if(MessageBox.Show(win,T("Przenieść plik do Kosza? Ikony przypisane do przycisków pozostaną bez zmian.","Move the file to the Recycle Bin? Assigned icons will stay unchanged.")+"\n"+path,
                "MF Launch Bar",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
            if(!MyIcons.CanRemove(path,data)){Render();return;}
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            Render();
        });
        void Refresh(){
            favorite.IsEnabled=ok.IsEnabled=selected!=null;
            favorite.Content=selected!=null && favorites.Contains(MyIcons.Id(selected.Data))
                ?T("★ Usuń z ulubionych","★ Remove from favorites"):T("☆ Dodaj do ulubionych","☆ Add to favorites");
            remove.IsEnabled=selectedFile!=null && tabs.SelectedIndex==1;
            foreach(var (id,star) in stars)star.Visibility=favorites.Contains(id)?Visibility.Visible:Visibility.Hidden;
        }
        void Select(Entry entry){
            selectedFile=tabs.SelectedIndex==1?Path.Combine(MyIcons.Folder,entry.Name):null;
            selected=entry;Refresh();preview.Children.Clear();
            foreach(int n in new[]{16,32,64})preview.Children.Add(Icon("",false,n,entry.Data));
        }
        void Save(bool toggle){
            if(selected==null)return;
            var id=MyIcons.Id(selected.Data);
            history.RemoveAll(e=>MyIcons.Id(e.Data)==id);
            history.Insert(0,selected with{Favorite=favorites.Contains(id)^toggle});
            history=history.Where((item,i)=>i<32 || item.Favorite).ToList();
            var temp=History+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(history));File.Move(temp,History,true);
            if(history[0].Favorite)favorites.Add(id);else favorites.Remove(id);
        }
        void Accept(){if(selected!=null){if(tabs.SelectedIndex!=1)MyIcons.Store(selected.Name,selected.Data);
            Save(false);win.DialogResult=true;}}
        IEnumerable<(string name,Func<byte[]?> load)> Items(){
            int tab=tabs.SelectedIndex;
            if(tab is 2 or 3){
                foreach(var e in history.Where(e=>tab==3 || e.Favorite))yield return(e.Name,()=>e.Data);
            }else if(tab==4 || tab==6 && file!=null && Path.GetExtension(file).ToLowerInvariant() is ".exe" or ".dll"){
                string[] paths=tab==6?[file!]:[Path.Combine(Environment.SystemDirectory,"imageres.dll"),Path.Combine(Environment.SystemDirectory,"shell32.dll")];
                foreach(var path in paths){
                    uint count=Math.Min(4096u,ExtractIconEx(path,-1,null,null,0));
                    for(int i=0;i<count;i++){int j=i;yield return(Path.GetFileName(path)+" #"+j,()=>Resource(path,j));}
                }
            }else if(tab==5){
                foreach(var d in new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms}){
                    var dir=Environment.GetFolderPath(d);if(!Directory.Exists(dir))continue;
                    foreach(var f in Directory.EnumerateFiles(dir,"*.lnk",new EnumerationOptions{RecurseSubdirectories=true,IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint}))
                        yield return(Path.GetFileNameWithoutExtension(f),()=>Icon(f,false,32).Source is BitmapSource bmp?Encode(bmp):null);
                }
            }else if(tab==6){if(file!=null)yield return(Path.GetFileName(file),()=>ImportIcon(file));}
            else if(tab==1){
                foreach(var path in MyIcons.Files(MyIcons.Folder))yield return(Path.GetFileName(path),()=>ImportIcon(path));
            }else yield return("MF Launch Bar",()=>Resource(Environment.ProcessPath!,0));
        }
        void Render(){
            grid.Children.Clear();preview.Children.Clear();stars.Clear();selected=null;selectedFile=null;Refresh();scroll.ScrollToTop();
            var entries=Items().Where(x=>x.name.Contains(query.Text,StringComparison.CurrentCultureIgnoreCase)).Skip(page*60).Take(61).ToArray();
            foreach(var (name,load) in entries.Take(60)){
                try{
                    if(load() is not {} bytes)continue;
                    var entry=new Entry(name,bytes,false);
                    var tile=new Grid{Width=46,Height=46};
                    tile.Children.Add(Icon("",false,32,bytes));
                    var star=new TextBlock{Text="★",Foreground=Brushes.DarkGoldenrod,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,FontSize=15};
                    stars.Add((MyIcons.Id(bytes),star));tile.Children.Add(star);
                    var button=new Button{Content=tile,ToolTip=name,Margin=new Thickness(3),Width=54,Height=54};
                    button.Click+=(_,_)=>Select(entry);
                    button.MouseDoubleClick+=(_,_)=>{Select(entry);Safe(Accept);};grid.Children.Add(button);
                }catch(Exception e)when(e is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException or FormatException){}
            }
            Refresh();
            if(page>0)grid.Children.Add(Btn("◀",()=>{page--;Render();}));
            if(entries.Length>60)grid.Children.Add(Btn("▶",()=>{page++;Render();}));
        }
        actions.Children.Add(Btn(T("Z pliku…","From file…"),()=>{
            var d=new OpenFileDialog{Filter=T("Ikony i programy","Icons and programs")+"|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.dll;*.exe",InitialDirectory=Path.Combine(Program.Home,"Ikony")};
            if(d.ShowDialog()!=true)return;
            file=d.FileName;
            if(tabs.Items.Count==6)tabs.Items.Add(T("Wybrany plik","Selected file"));
            query.Clear();tabs.SelectedIndex=6;page=0;Render();
            if(Path.GetExtension(file).ToLowerInvariant() is not (".dll" or ".exe"))Select(new(Path.GetFileName(file),ImportIcon(file),false));
        }));
        actions.Children.Add(Btn(T("Otwórz folder ikon","Open icons folder"),()=>Open(MyIcons.Folder)));
        actions.Children.Add(remove);
        foot.Children.Add(favorite);foot.Children.Add(ok);foot.Children.Add(Btn(Get("Anuluj"),win.Close));
        var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
        refresh.Tick+=(_,_)=>{refresh.Stop();if(win.IsVisible && tabs.SelectedIndex==1)Safe(Render);};
        using var watcher=new FileSystemWatcher(MyIcons.Folder);
        void Changed(object sender,FileSystemEventArgs args){
            win.Dispatcher.InvokeAsync(()=>{if(win.IsVisible && tabs.SelectedIndex==1){refresh.Stop();refresh.Start();}});
        }
        watcher.Created+=Changed;watcher.Deleted+=Changed;watcher.Changed+=Changed;watcher.Renamed+=Changed;
        watcher.EnableRaisingEvents=true;
        win.Closed+=(_,_)=>refresh.Stop();
        tabs.SelectionChanged+=(_,_)=>{page=0;Safe(Render);};query.TextChanged+=(_,_)=>{page=0;Safe(Render);};
        tabs.SelectedIndex=1;
        return win.ShowDialog()==true?selected?.Data:null;
    }
}
