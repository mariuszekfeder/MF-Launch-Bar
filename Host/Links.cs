using Microsoft.Win32;
public partial class Editor
{
    internal static byte[]? PickIcon()
    {
        var d = new OpenFileDialog { Filter = UiText.Get("Ikony i obrazy|*.ico;*.png;*.jpg;*.jpeg;*.bmp"), InitialDirectory = Path.Combine(Program.Home, "Ikony") };
        return d.ShowDialog() == true ? ImportIcon(d.FileName) : null;
    }
    string? expandedLink;
    Action? saveBranch;
    readonly Dictionary<string,List<FolderLink>> liveFolders=new();
    internal static string? PickReplacement()
    {
        var dialog=new OpenFileDialog{Title=UiText.Get("Wskaż działający skrót, program lub plik"),DereferenceLinks=false,CheckFileExists=true};
        return dialog.ShowDialog()==true?dialog.FileName:null;
    }
    internal static FolderLink ReplaceFile(FolderLink item,string path) =>
        item with{Path=StoredShortcut.Keep(path),Arguments=null,Tlb=false,Browse=false};
    void Links()
    {
        group = Math.Clamp(group, -2, b.Groups.Count - 1);
        Choose(UiText.Get("Miejsce na pasku"), new[] { UiText.Get("Miejsca"), UiText.Get("Przypięte skróty") }.Concat(b.Groups.Select(g => g.Name)).ToArray(), group + 2, v => { branch.Clear(); group = v - 2; Page(); });
        Actions(Btn(UiText.Get("+ Nowa grupa"), () => { group = b.Groups.Count; b.Groups.Add(new(UiText.Get("Nowa grupa"), [])); l.Opt("Grupy").Enabled = true; RefreshPage(); }),
            Btn(UiText.Get("Importuj foldery z True Launch Bar…"), () =>
            {
                var dialog = new OpenFolderDialog { Title = UiText.Get("Wybierz foldery ze skrótami"), Multiselect = true, InitialDirectory = TlbImport.QuickLaunch };
                if (dialog.ShowDialog(this) != true) return;
                var copy = Profile.Clone(l);
                int selected = group;
                foreach (var path in dialog.FolderNames) selected = TlbImport.Merge(copy, path);
                draft.Bars[index] = copy;
                group = selected;
                RefreshPage();
            }));
        Hint(UiText.Get("Import dodaje odwołania do skrótów. Zachowaj oryginalne foldery na dysku. Ponowny import uzupełni grupy o nowe pozycje."));
        if (group == -2)
        {
            TitleRow(UiText.Get("Miejsca"));
            Toggle(UiText.Get("Pokaż na pasku"), l.Opt("Miejsca").Enabled, v => l.Opt("Miejsca").Enabled = v);
            LabelPicker(l.PlacesFont,null,v=>l.PlacesFont=v);
            TextField(UiText.Get("Nazwa przycisku"), l.PlacesName, v => l.PlacesName = v);
            Toggle(UiText.Get("Pokaż nazwę przy ikonie"), l.PlacesLabel, v => l.PlacesLabel = v);
            Actions(Btn(UiText.Get("Zmień ikonę…"), () => { if (PickIcon() is byte[] data) { l.PlacesIcon = data; Changed(); } }),
                Btn(UiText.Get("Przywróć ikonę folderu"), () => { l.PlacesIcon = null; Changed(); }));
            return;
        }
        Hint(UiText.Get("Rozwiń wybrany skrót, aby zmienić jego czcionkę, kolory i ikonę."));
        var links = group < 0 ? b.Pins : b.Groups[group].Folders;
        var crumbs=new List<string>();
        foreach(var id in branch.ToArray())
        {
            var parent=links.FirstOrDefault(x=>x.BarId==id);
            if(parent==null){branch.RemoveRange(crumbs.Count,branch.Count-crumbs.Count);break;}
            if(parent.Children!=null)links=parent.Children;
            else if(parent.Tlb && parent.Browse && liveFolders.TryGetValue(id,out var list))
            {
                saveBranch=TlbImport.Localize(links,parent,list,saveBranch);
                links=list;
            }
            else {branch.RemoveRange(crumbs.Count,branch.Count-crumbs.Count);break;}
            crumbs.Add(parent.Name);
        }
        if(branch.Count>0)
        {
            TitleRow(string.Join("  ›  ",crumbs));
            Actions(Btn(UiText.Get("← Poziom wyżej"),()=>{branch.RemoveAt(branch.Count-1);Page();}));
            Hint(UiText.Format("Liczba pozycji w podmenu: {links.Count}. Po pierwszej zmianie pasek zapamięta własną listę. Pliki w folderze źródłowym pozostaną bez zmian.", "Liczba pozycji w podmenu: {0}. Po pierwszej zmianie pasek zapamięta własną listę. Pliki w folderze źródłowym pozostaną bez zmian.", links.Count));
        }
        if (group >= 0 && branch.Count==0)
        {
            FolderGroup g = b.Groups[group];
            void Update(FolderGroup next) { b.Groups[group] = g = next; Changed(); }
            CustomizeGroup(g,change=>Update(change(g)));
            TextField(UiText.Get("Nazwa grupy"), g.Name, v => Update(g with { Name = v }));
            Toggle(UiText.Get("Pokaż nazwę przy ikonie"), g.ShowName, v => Update(g with { ShowName = v }));
            Actions(Btn(UiText.Get("Zmień ikonę…"), () => { if (PickIcon() is byte[] data) Update(g with { IconPng = data }); }),
                Btn(UiText.Get("Przywróć ikonę folderu"), () => Update(g with { IconPng = null })),
                Btn(UiText.Get("Usuń grupę"), () => { if (Confirm(UiText.Get("Usunąć grupę ze skrótami z paska?"))) { b.Groups.RemoveAt(group); group = -1; RefreshPage(); } }));
        }
        void AddLink(FolderLink item) { links.Add(item); l.Opt(group < 0 ? "Skróty" : "Grupy").Enabled = true; RefreshPage(); }
        void Folder(bool browse)
        {
            var d = new OpenFolderDialog();
            if (d.ShowDialog(this) == true) AddLink(Strip.Link(d.FolderName) with { Browse = browse });
        }
        TitleRow(UiText.Get("Dodawanie skrótów"));
        Actions(Btn(T("+ Odstęp","+ Space"),()=>AddLink(new FolderLink("",""){Divider=true,Spacer=16})));
        if(group>=0) Actions(Btn(UiText.Get("+ Podmenu"),()=>AddLink(new FolderLink(UiText.Get("Nowe podmenu"),""){Children=[]})),
            Btn(UiText.Get("+ Sekcja"),()=>AddLink(new FolderLink(UiText.Get("Sekcja"),""){Divider=true,Collapsible=true})),
            Btn(UiText.Get("+ Separator"),()=>AddLink(new FolderLink("",""){Divider=true})),
            Btn(UiText.Get("+ Nowa kolumna"),()=>AddLink(new FolderLink("",""){Divider=true,BreakBefore=true,VerticalLine=true})));
        else Actions(Btn(UiText.Get("+ Separator paska"),()=>AddLink(new FolderLink("",""){Divider=true,VerticalLine=true})));
        Actions(Btn(UiText.Get("Wykryte programy z menu Start…"),()=>{
            if(SelectProgram() is string path) AddLink(new FolderLink(Path.GetFileNameWithoutExtension(path),StoredShortcut.Keep(path)));
        }));
        Actions(Btn(UiText.Get("Folder…"), () => Folder(false)), Btn(UiText.Get("Rozwijany folder…"), () => Folder(true)),
            Btn(UiText.Get("Program lub plik…"), () =>
            {
                var d = new OpenFileDialog { Multiselect = true, DereferenceLinks = false };
                if (d.ShowDialog(this) == true) foreach (var path in d.FileNames) AddLink(Strip.NewLink(path,l.Menu.Clean));
            }));
        Hint(UiText.Get("Aby utworzyć folder na dysku, użyj funkcji Nowy folder w oknie wyboru. Usuwanie skrótów pozostawia pliki na dysku."));
        foreach (int i in Enumerable.Range(0, links.Count))
        {
            var link = links[i]; bool dir = Directory.Exists(link.Path);
            void Update(FolderLink next) { links[i] = link = next; Changed(); }
            void Move(int delta)
            {
                int j = Math.Clamp(i + delta, 0, links.Count - 1);
                if (ReferenceEquals(links,b.Pins))
                {
                    int from=l.ItemOrder.IndexOf("Skróty:"+link.BarId);
                    int to=l.ItemOrder.IndexOf("Skróty:"+links[j].BarId);
                    if (from>=0 && to>=0) (l.ItemOrder[from],l.ItemOrder[to])=(l.ItemOrder[to],l.ItemOrder[from]);
                }
                links.RemoveAt(i); links.Insert(j, link); RefreshPage();
            }
            if(link.Divider)
            {
                TitleRow(link.Spacer>0?T("Odstęp","Space"):link.Name.Length==0?UiText.Get("Separator"):link.Name);
                if(link.Spacer>0)Range(T("Rozmiar w px","Size in px"),link.Spacer,1,200,n=>Update(link with{Spacer=n}));
                if(group>=0 && link.Spacer==0)
                {
                    TextField(UiText.Get("Nagłówek"),link.Name,v=>Update(link with{Name=v}));
                    Toggle(UiText.Get("Zwijana sekcja"),link.Collapsible,v=>Update(link with{Collapsible=v}));
                    Toggle(UiText.Get("Pionowa linia"),link.VerticalLine,v=>Update(link with{VerticalLine=v}));
                    Toggle(UiText.Get("Nowa kolumna"),link.BreakBefore,v=>Update(link with{BreakBefore=v}));
                }
                Actions(Btn("↑",()=>Move(-1)),Btn("↓",()=>Move(1)),Btn(UiText.Get("Usuń separator"),()=>{links.RemoveAt(i);RefreshPage();}));
                continue;
            }
            void EnterMenu()
            {
                if(link.Children==null)liveFolders[link.BarId]=TlbImport.Read(link.Path);
                branch.Add(link.BarId);
                Page();
            }
            bool submenu=link.Children!=null || (link.Tlb && link.Browse && dir);
            if(submenu)Actions(Btn(UiText.Get("Pokaż skróty w „")+link.Name+"”…",EnterMenu));
            var head = new StackPanel { Orientation = Orientation.Horizontal };
            head.Children.Add(UI.Icon(link.Path, dir || link.Children!=null, 25, link.IconPng, l.ShortcutArrows));
            head.Children.Add(new TextBlock { Text = link.Name, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold });
            var expander = new Expander { Header = head, Margin = new Thickness(0, 6, 0, 6) };
            Body.Children.Add(expander); int start = Body.Children.Count;
            if(submenu) Actions(Btn(UiText.Get("Pokaż i edytuj skróty…"),EnterMenu));
            if(link.Children!=null && link.Tlb)
            {
                Hint(UiText.Get("Lokalna lista skrótów MF Launch Bar"));
                if(dir) Actions(Btn(UiText.Get("Przywróć listę z folderu…"),()=>{
                    if(Confirm(UiText.Get("Zastąpić własną listę bieżącą zawartością folderu?"))){Update(link with {Children=null});RefreshPage();}
                }));
            }
            Hint(link.Path);
            if(link.Children==null) Actions(Btn(T("Właściwości skrótu…","Shortcut properties…"),()=>{
                if(LinkDialog.Edit(link) is {} next){Update(next);RefreshPage();}
            }));
            if(!dir && link.Children==null)
                Actions(Btn(UiText.Get("Wskaż inny plik…"),()=>{if(PickReplacement() is string path){Update(ReplaceFile(link,path));RefreshPage();}}),
                    Btn(UiText.Get("Odepnij skrót"),()=>{links.RemoveAt(i);RefreshPage();}));
            if(link.Children==null && !dir && !Strip.SystemFolders.ContainsKey(link.Path) && !Strip.Web(link.Path) && !File.Exists(link.Path))
            {
                Hint(UiText.Get("Nie znaleziono pliku na tym komputerze."));
                Actions(Btn(UiText.Get("Znajdź zamiennik w menu Start…"),()=>{
                    if(SelectProgram(Path.GetFileNameWithoutExtension(link.Path)) is string replacement)
                    {
                        Update(ReplaceFile(link,replacement));
                        RefreshPage();
                    }
                }));
            }
            TextField(UiText.Get("Nazwa"), link.Name, v => Update(link with { Name = v }));
            if (dir && link.Children==null) Toggle(UiText.Get("Rozwijaj jako menu"), link.Browse, v => Update(link with { Browse = v }));
            else if(link.Children==null) TextField(UiText.Get("Argumenty"), link.Arguments, v => Update(link with { Arguments = v }));
            CustomizeLink(link,change=>Update(change(link)));
            Actions(Btn("↑", () => Move(-1)), Btn("↓", () => Move(1)),
                Btn(UiText.Get("Wybierz ikonę…"), () => { if (PickIcon() is byte[] data) { Update(link with { IconPng = data }); RefreshPage(); } }),
                Btn(UiText.Get("Domyślna"), () => { Update(link with { IconPng = null }); RefreshPage(); }),
                Btn(UiText.Get("Odepnij"), () => { links.RemoveAt(i); RefreshPage(); }));
            var inner = new StackPanel();
            while (Body.Children.Count > start) { var item = Body.Children[start]; Body.Children.RemoveAt(start); inner.Children.Add(item); }
            expander.Content = inner;
            expander.IsExpanded=expandedLink==link.BarId;
            expander.Expanded+=(_,_)=>expandedLink=link.BarId;
            expander.Collapsed+=(_,_)=>{if(expandedLink==link.BarId)expandedLink=null;};
        }
    }
}




