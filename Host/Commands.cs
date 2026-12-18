using Microsoft.Win32;
sealed partial class Strip
{
    static (List<FolderLink> source, FolderLink link, Action? save,bool cut)? clip;
    internal static void ClearClipboard()=>clip=null;
    MenuItem Sub(ItemsControl parent,string name)
    {
        var item=new StableMenuItem(l){Header=name};
        StyleEntry(item);
        StyleSubmenu(item,name);
        parent.Items.Add(item);
        return item;
    }
    void OrderCommands(ContextMenu menu,int start)
    {
        var entries=menu.Items.OfType<MenuItem>().Skip(start).ToList();
        foreach(var item in entries)menu.Items.Remove(item);
        foreach(var key in l.Menu.Commands.Distinct())
        {
            var item=entries.FirstOrDefault(x=>x.Header?.ToString()==MenuPreferences.Caption(key) ||
                key=="remove" && x.Header?.ToString()==Get("Odepnij podmenu"));
            if(item!=null)menu.Items.Add(item);
        }
        foreach(var extra in entries.Where(x=>x.Uid=="folder"))menu.Items.Add(extra);
    }
    static bool ConfirmAction(string message)=>MessageBox.Show(message,"MF Launch Bar",MessageBoxButton.YesNo,
        MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;
    void Modify(Action action,Action? persist=null)
    {
        if(l.Menu.Locked || !Access.Check() || !Program.Current.Bars.Contains(l))return;
        action();
        persist?.Invoke();
        Program.SaveLater();
    }
    void Transfer(List<FolderLink> from,FolderLink link,List<FolderLink> target,bool move,Action? save,Action? persist=null)
    {
        if(Contains(link,target) || target==b.Pins && link.Children!=null || move && from==target)return;
        if(move && !from.Contains(link))return;
        Modify(()=>{
            if(move){from.Remove(link);save?.Invoke();}
            target.Add(move?link:Duplicate(link));
            if(target==b.Pins)l.Opt("Skróty").Enabled=true;
            if(move)clip=null;
        },persist);
    }
    void Paste(List<FolderLink> target,Action? persist=null)
    {
        if(clip is {} c)Transfer(c.source,c.link,target,c.cut,c.save,persist);
        else if(Clipboard.ContainsFileDropList())Modify(()=>InsertFiles(target,target.Count,Clipboard.GetFileDropList().Cast<string>().ToArray(),l.Menu.Clean),persist);
    }
    void ExtraCommands(ContextMenu menu,FolderLink link,List<FolderLink>? source,Action? save)
    {
        if(link.Children==null && (SystemFolders.ContainsKey(link.Path)||File.Exists(link.Path)||Directory.Exists(link.Path)||Web(link.Path)))
        {
            Add(menu,Get("Otwórz"),()=>Launch(link));
            if(!Web(link.Path) && !SystemFolders.ContainsKey(link.Path))
            {
                Add(menu,MenuPreferences.Caption("admin"),()=>Launch(link,true));
                Add(menu,MenuPreferences.Caption("locate"),()=>Locate(link.Path));
            }
        }
        if(l.Menu.Locked || source==null)return;
        void Replace(Func<FolderLink,FolderLink> change)
        {
            int index=source.IndexOf(link);
            if(index>=0)Modify(()=>source[index]=change(link),save);
        }
        void Edit(int tab)
        {
            if(!Access.Check())return;
            if(LinkDialog.Edit(link,tab) is {} next)
            {
                int i=source.IndexOf(link);
                if(i<0)return;
                source[i]=next;save?.Invoke();Program.SaveLater();
            }
        }
        Add(menu,MenuPreferences.Caption("cut"),()=>clip=(source,link,save,true));
        Add(menu,MenuPreferences.Caption("copy"),()=>clip=(source,link,save,false));
        Add(menu,MenuPreferences.Caption("paste"),()=>Paste(link.Children??source,save));
        foreach(bool move in new[]{true,false})
        {
            var destinations=Sub(menu,MenuPreferences.Caption(move?"move":"send"));
            foreach(var group in b.Groups)
                foreach(var (name,list) in Branches(group.Name,group.Folders))
                {
                    if(!Contains(link,list) && (!move || list!=source))
                        Add(destinations,name,()=>Transfer(source,link,list,move,save));
                    foreach(var folder in list.Where(x=>x.Tlb && x.Browse && x.Children==null && x!=link))
                    {
                        if(Contains(link,list))continue;
                        Add(destinations,name+" › "+folder.Name,()=>{
                            var children=TlbImport.Read(folder.Path);
                            Transfer(source,link,children,move,save,TlbImport.Localize(list,folder,children,null));
                        });
                    }
                }
            destinations.IsEnabled=destinations.HasItems;
        }
        Add(menu,MenuPreferences.Caption("duplicate"),()=>Modify(()=>source.Insert(source.IndexOf(link)+1,Duplicate(link)),save));
        Add(menu,MenuPreferences.Caption("rename"),()=>{
            if(Ask(Get("Nazwa"),link.Name) is {} name)Replace(x=>x with{Name=name});
        });
        var style=Sub(menu,Get("Wygląd"));
        Add(style,Get("Zmień ikonę…"),()=>{if(Editor.PickIcon() is {} icon)Replace(x=>x with{IconPng=icon});});
        Add(style,T("Przywróć oryginalną ikonę","Restore original icon"),()=>Replace(x=>x with{IconPng=null}));
        var sizes=Sub(style,T("Rozmiar ikony","Icon size"));
        foreach(int size in new[]{0,16,24,32,48,64,96})Add(sizes,size==0?T("Domyślny","Default"):size+" px",()=>Replace(x=>x with{Size=size}));
        Add(style,link.IconOnly?Get("Pokaż nazwę"):Get("Ukryj nazwę"),()=>Replace(x=>x with{IconOnly=!x.IconOnly,ViewMode=x.IconOnly?1:2}));
        Add(style,Get("Dziedzicz wygląd"),()=>Replace(x=>x with{Size=0,Font=null,Typeface=null,Background=null,Ink=null,States=null,IconOnly=false,ViewMode=0}));
        if(link.Tlb && link.Browse && link.Children==null && Directory.Exists(link.Path))
        {
            var commands=Sub(menu,T("Podmenu","Submenu"));
            var children=TlbImport.Read(link.Path);
            FolderCommands(commands,children,TlbImport.Localize(source,link,children,save));
            commands.Uid="folder";
        }
        else if(link.Children==null)
        {
            Add(style,T("Czcionka, kolory i grafika…","Font, colors and image…"),()=>Edit(2));
            Add(menu,MenuPreferences.Caption("properties"),()=>Edit(0));
            if(source!=b.Pins)Add(menu,MenuPreferences.Caption("pin"),()=>Transfer(source,link,b.Pins,false,save));
        }
        else
        {
            var commands=Sub(menu,T("Podmenu","Submenu"));
            FolderCommands(commands,link.Children,save);
            commands.Uid="folder";
        }
    }
    static string? Ask(string label,string initial="")
    {
        var text=Microsoft.VisualBasic.Interaction.InputBox(label,"MF Launch Bar",initial).Trim();
        return text.Length==0?null:text;
    }
    void FolderCommands(ItemsControl menu,List<FolderLink> links,Action? save=null)
    {
        Add(menu,T("Uruchom wszystkie programy","Run all programs"),()=>RunMany(links.Where(x=>Matches(x.Apps,activeApp,Running))));
        if(l.Menu.Locked)return;
        var create=Sub(menu,T("Nowy","New"));
        void Insert(FolderLink item)=>Modify(()=>links.Add(item),save);
        void Files(bool program)
        {
            var dialog=new OpenFileDialog{Multiselect=true,DereferenceLinks=false,Filter=program?"EXE / LNK|*.exe;*.lnk|*.*|*.*":"*.*|*.*"};
            if(dialog.ShowDialog()==true)Modify(()=>InsertFiles(links,links.Count,dialog.FileNames,l.Menu.Clean),save);
        }
        Add(create,T("Skrót do programu…","Program shortcut…"),()=>Files(true));
        Add(create,T("Skrót do pliku…","File shortcut…"),()=>Files(false));
        Add(create,T("Skrót internetowy…","Web shortcut…"),()=>{
            if(Ask("URL","https://") is not string addr)return;
            if(!Web(addr))throw new InvalidDataException(T("Podaj adres HTTP lub HTTPS.","Enter an HTTP or HTTPS address."));
            Insert(new(new Uri(addr).Host,addr));
        });
        Add(create,Get("Rozwijany folder…"),()=>{
            var d=new OpenFolderDialog();
            if(d.ShowDialog()==true)Insert(NewLink(d.FolderName));
        });
        VirtualCommands(create,Insert);
        Add(create,T("Podmenu…","Submenu…"),()=>{if(Ask(Get("Nazwa")) is {} n)Insert(new(n,""){Children=[]});});
        Add(create,T("Separator poziomy","Horizontal separator"),()=>Insert(new("",""){Divider=true}));
        Add(create,T("Separator pionowy","Vertical separator"),()=>Insert(new("",""){Divider=true,VerticalLine=true}));
        Add(create,Get("Zwijana sekcja"),()=>{if(Ask(Get("Nagłówek")) is {} n)Insert(new(n,""){Divider=true,Collapsible=true});});
        Add(create,Get("Nowa kolumna"),()=>Insert(new("",""){Divider=true,VerticalLine=true,BreakBefore=true}));
        Add(create,T("Odstęp…","Space…"),()=>{if(int.TryParse(Ask("px","16"),out int n))Insert(new("",""){Divider=true,Spacer=Math.Clamp(n,1,200)});});
        Add(menu,T("Wklej","Paste"),()=>Paste(links,save));
        Add(menu,T("Importuj skróty…","Import shortcuts…"),()=>Files(false));
        var sort=Sub(menu,T("Sortuj według","Sort by"));
        void Sort(Func<FolderLink,IComparable> key)=>Modify(()=>{
            int i=0;
            while(i<links.Count)
            {
                if(links[i].Divider){i++;continue;}
                int end=links.FindIndex(i,x=>x.Divider);
                if(end<0)end=links.Count;
                var sorted=links.GetRange(i,end-i).OrderBy(key).ThenBy(x=>x.Name,StringComparer.CurrentCultureIgnoreCase).ToArray();
                foreach(var x in sorted)links[i++]=x;
            }
        },save);
        Add(sort,Get("Nazwa"),()=>Sort(x=>x.Name.ToUpperInvariant()));
        Add(sort,T("Typ","Type"),()=>Sort(x=>Path.GetExtension(x.Path)));
        Add(sort,T("Data modyfikacji","Modified date"),()=>Sort(x=>File.Exists(x.Path)?-File.GetLastWriteTimeUtc(x.Path).Ticks:0L));
    }
    void GroupCommands(ContextMenu menu,FolderGroup group)
    {
        Add(menu,Get("Otwórz"),()=>{if(menu.PlacementTarget is Button btn)Show(btn,Group(group));});
        FolderCommands(menu,group.Folders);
        if(l.Menu.Locked)return;
        void Change(Func<FolderGroup,FolderGroup> edit)=>Modify(()=>b.Groups[b.Groups.IndexOf(group)]=edit(group));
        var view=Sub(menu,T("Widok","View"));
        string[] names=[T("Mieszany","Mixed"),T("Lista","List"),Get("Tylko ikony w menu"),T("Miniatury","Thumbnails")];
        foreach(int i in Enumerable.Range(0,names.Length))Add(view,names[i],()=>Change(x=>x with{ViewMode=i,IconOnly=false}));
        var columns=Sub(menu,T("Układ menu","Menu layout"));
        foreach(int i in Enumerable.Range(1,6))Add(columns,i.ToString(),()=>Change(x=>x with{Columns=i}));
        var appearance=Sub(menu,Get("Wygląd"));
        Add(appearance,T("Tło menu PNG…","Menu background PNG…"),()=>{
            if(Editor.SelectPicture(false) is {} image)Change(x=>x with{Wallpaper=image});
        });
        Add(appearance,Get("Dziedzicz wygląd"),()=>Change(x=>x with{Size=0,Font=null,Typeface=null,Background=null,Ink=null,States=null,Wallpaper=null}));
        Add(appearance,T("Czcionka i kolory…","Font and colors…"),()=>Program.Edit(l,4,b.Groups.IndexOf(group)));
        Add(menu,T("Zmień nazwę","Rename"),()=>{if(Ask(Get("Nazwa"),group.Name) is {} name)Change(x=>x with{Name=name});});
        Add(menu,Get("Zmień ikonę…"),()=>{if(Editor.PickIcon() is {} icon)Change(x=>x with{IconPng=icon});});
        Add(menu,T("Usuń grupę","Remove group"),()=>{
            if(ConfirmAction(T("Usunąć grupę z paska? ","Remove group from toolbar? ")+group.Name))Modify(()=>b.Groups.Remove(group));
        });
    }
}
