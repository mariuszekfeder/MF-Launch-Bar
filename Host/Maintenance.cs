public partial class Editor
{
    System.Threading.CancellationTokenSource? scanning;
    bool subfolders=true;
    int filter;
    static string Label(Health state)=>state switch {
        Health.Available=>T("Dostępny","Available"), Health.Broken=>T("Uszkodzony","Broken"),
        Health.Offline=>T("Niedostępny","Offline"), Health.Duplicate=>T("Duplikat","Duplicate"),
        _=>T("Odnośnik","Link")};
    async void Maintenance()
    {
        scanning=new();
        var token=scanning.Token;
        var bar=b;
        var nested=new CheckBox{Content=T("Uwzględnij podmenu i foldery","Include submenus and folders"),IsChecked=subfolders,VerticalAlignment=VerticalAlignment.Center};
        nested.Click+=(_,_)=>{subfolders=nested.IsChecked==true;Page();};
        Actions(Btn(T("Sprawdź ponownie","Rescan"),()=>Page()),nested);
        var progress=new TextBlock{Text=T("Sprawdzanie skrótów…","Checking shortcuts…"),TextWrapping=TextWrapping.Wrap};
        Body.Children.Add(progress);
        try
        {
            var result=await System.Threading.Tasks.Task.Run(()=>ShortcutScan.Run(bar,subfolders,token),token);
            if(token.IsCancellationRequested)return;
            Body.Children.Remove(progress);
            ScanResults(result,token);
        }
        catch(Exception ex){if(!token.IsCancellationRequested)progress.Text=ex.Message;}
    }
    void ScanResults(ShortcutScan scan,System.Threading.CancellationToken token)
    {
        var all=scan.Entries;
        bool Problem(ScanEntry e)=>e.State is Health.Broken or Health.Offline or Health.Duplicate;
        TitleRow(T("Skróty","Shortcuts")+" · "+all.Count+"     "+T("Problemy","Issues")+" · "+all.Count(Problem));
        string Count(Health h)=>Label(h)+" ("+all.Count(e=>e.State==h)+")";
        var states=Enum.GetValues<Health>();
        Hint(string.Join("    ·    ",states.Select(Count)));
        foreach(var warning in scan.Warnings.Take(6))Hint(T("Pominięto · ","Skipped · ")+warning);
        var choice=new ComboBox{ItemsSource=new[]{T("Wszystkie","All"),T("Tylko problemy","Issues only")}.Concat(states.Select(Count)),SelectedIndex=filter,MinWidth=155,Padding=new Thickness(5),Margin=new Thickness(0,0,6,5)};
        var remove=Btn("",()=>{});
        var selected=new HashSet<ScanEntry>();
        var checks=new List<(CheckBox Box,ScanEntry Entry)>();
        void Update()
        {
            int n=checks.Count(c=>c.Box.IsChecked==true);
            remove.Content=T("Odepnij zaznaczone","Unpin selected")+" ("+n+")";
            remove.IsEnabled=n>0;
        }
        remove.Click+=(_,_)=>Safe(()=>{
            var items=checks.Where(c=>c.Box.IsChecked==true).Select(c=>c.Entry).ToList();
            if(items.Count==0 || !Confirm(T($"Odpiąć {items.Count} skrótów? Pliki pozostaną na dysku. Przed zmianą powstanie kopia profilu.",
                $"Unpin {items.Count} shortcuts? Files will stay on disk. A profile backup will be created first.")))return;
            draft.Save(Profile.BackupPath("Konserwacja"));
            foreach(var entry in items)entry.Change(null);
            liveFolders.Clear();RefreshPage();
        });
        var bulk=Btn(T("Zaznacz uszkodzone","Select broken"),()=>{
            selected.Clear();
            foreach(var c in checks)if((c.Box.IsChecked=c.Box.IsEnabled && c.Entry.State==Health.Broken)==true)selected.Add(c.Entry);
            Update();
        });
        Actions(choice,bulk,remove);
        Hint(T("Zaznaczenie służy do odpinania. Zmiany zatwierdź przyciskiem Zastosuj. Edycja podmenu TLB zapisze jego listę w profilu. Zwykłe foldery są tylko do odczytu.",
            "Select entries to unpin. Click Apply to save changes. Editing a TLB submenu saves its list in the profile. Ordinary folders are read-only."));
        var rows=new StackPanel();Body.Children.Add(rows);
        int page=0;
        
        void Draw()
        {
            rows.Children.Clear();checks.Clear();
            var shown=all.Where(e=>filter==0 || (filter==1?Problem(e):(int)e.State==filter-2)).ToList();
            string? section=null;
            foreach(var entry in shown)
            {
                var item=entry.Item;
                var check=new CheckBox{Content=item.Name+"  ·  "+Label(entry.State),IsEnabled=!entry.ReadOnly,
                    VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(6,4,0,4),
                    Foreground=Paint(entry.State switch{Health.Broken=>0xAC2424,Health.Offline=>0x966000,Health.Duplicate=>0x1555A0,_=>0x007568})};
                check.IsChecked=selected.Contains(entry);
                checks.Add((check,entry));
            }
            bulk.IsEnabled=checks.Any(c=>c.Box.IsEnabled && c.Entry.State==Health.Broken);
            Update();
            if(shown.Count==0)rows.Children.Add(new TextBlock{Text=T("Brak pasujących pozycji.","No matching entries.")});
            foreach(var (check,entry) in checks.Skip(page*30).Take(30))
            {
                var item=entry.Item;
                if(section!=entry.Section)
                {
                    section=entry.Section;
                    rows.Children.Add(new TextBlock{Text=section+"  ·  "+shown.Count(c=>c.Section==section),FontWeight=FontWeights.SemiBold,Foreground=Paint(0x006A63),Margin=new Thickness(0,12,0,4)});
                }
                check.Click+=(_,_)=>{if(check.IsChecked==true)selected.Add(entry);else selected.Remove(entry);Update();};
                var line=new WrapPanel();
                if(entry.State!=Health.Offline)line.Children.Add(Icon(item.Path,false,22,item.IconPng));
                line.Children.Add(check);
                rows.Children.Add(line);
                var storage=entry.Stored?T("Kopia paska","Bar copy"):entry.ReadOnly?T("Tylko odczyt","Read-only"):T("Zewnętrzny","External");
                rows.Children.Add(new TextBlock{Text=storage+" · "+entry.Target,ToolTip=item.Path,TextWrapping=TextWrapping.Wrap,FontSize=12,Foreground=Paint(0x51677C),Margin=new Thickness(0,0,0,5)});
                var buttons=new WrapPanel();rows.Children.Add(buttons);
                void Repair(string? replacement)
                {
                    if(replacement==null || token.IsCancellationRequested)return;
                    entry.Change(ReplaceFile(item,replacement));
                    liveFolders.Clear();RefreshPage();
                }
                if(!entry.ReadOnly)
                {
                    buttons.Children.Add(Btn(Get("Wskaż inny plik…"),()=>Repair(PickReplacement())));
                    buttons.Children.Add(Btn(T("Szukaj w menu Start…","Find in Start…"),()=>Repair(SelectProgram(item.Name))));
                    if(entry.State is Health.Broken or Health.Offline)
                    {
                        var auto=Btn(T("Znajdź automatycznie","Auto-find"),()=>{});
                        auto.Click+=async (_,_)=>{
                            auto.IsEnabled=false;
                            try
                            {
                                var match=await System.Threading.Tasks.Task.Run(()=>ShortcutScan.Suggest(entry));
                                if(token.IsCancellationRequested)return;
                                if(match==null)MessageBox.Show(this,T("Nie znaleziono zamiennika. Wskaż plik ręcznie.","No match found. Select a file manually."));
                                else if(Confirm(T("Zastąpić skrót proponowanym plikiem?","Replace the shortcut with this file?")+"\n"+item.Name+"\n"+match+"\n"+Strip.TargetPath(match,out _)))Repair(match);
                            }catch(Exception ex){if(!token.IsCancellationRequested)MessageBox.Show(this,ex.Message);}
                            finally{auto.IsEnabled=true;}
                        };
                        buttons.Children.Add(auto);
                    }
                }
                if(Path.IsPathFullyQualified(entry.Target) && entry.State!=Health.Offline)
                    buttons.Children.Add(Btn(T("Lokalizacja","Location"),()=>{
                        var folder=Path.GetDirectoryName(entry.Target);
                        if(Directory.Exists(folder))Open(folder);else MessageBox.Show(this,T("Folder jest niedostępny.","Folder unavailable."));
                    }));
            }
            if(shown.Count>30)
            {
                var pager=new WrapPanel();
                void Go(int n){page=n;Draw();Scroll.ScrollToTop();}
                if(page>0)pager.Children.Add(Btn("‹",()=>Go(page-1)));
                pager.Children.Add(new TextBlock{Text=$" {page+1} / {(shown.Count+29)/30} ",VerticalAlignment=VerticalAlignment.Center});
                if((page+1)*30<shown.Count)pager.Children.Add(Btn("›",()=>Go(page+1)));
                rows.Children.Add(pager);
            }
        }
        choice.SelectionChanged+=(_,_)=>{selected.Clear();filter=choice.SelectedIndex;page=0;Draw();};
        Draw();
    }
}
