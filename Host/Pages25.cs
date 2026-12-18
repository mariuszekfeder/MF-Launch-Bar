public partial class Editor
{
    void MenuPage()
    {
        var m=l.Menu;
        SectionOptions();
        Range(T("Minimalna szerokość","Minimum width"),m.Width,150,900,n=>m.Width=n);
        Range(T("Maksymalna wysokość","Maximum height"),m.Height,180,1800,n=>m.Height=n);
        Range(Get("Ikony w menu (px)"),l.MenuSize,16,64,n=>l.MenuSize=n);
        Range(T("Odstępy między pozycjami","Row spacing"),m.Spacing,0,40,n=>m.Spacing=n);
        Range(T("Odstęp między menu","Submenu gap"),m.Gap,-10,24,n=>m.Gap=n);
        Range(T("Grubość separatorów","Separator thickness"),m.Line,1,8,n=>m.Line=n);
        Range(Get("Przezroczystość tła (%)"),m.Transparency,0,100,n=>m.Transparency=n);
        TitleRow(T("Zachowanie","Behavior"));
        Toggle(T("Wpisz tekst w grupie, aby przeszukać podmenu","Type in a group to search submenus"),m.Search,x=>m.Search=x);
        Toggle(T("Pozostaw menu otwarte po uruchomieniu","Keep menu open after launch"),m.KeepOpen,v=>m.KeepOpen=v);
        Toggle(T("Zamykaj po kliknięciu poza menu","Close when clicking outside"),m.ClickOutside,v=>m.ClickOutside=v);
        Toggle(T("Dopasuj do obszaru roboczego","Fit to work area"),m.Fit,v=>m.Fit=v);
        Range(T("Otwarcie podmenu (ms)","Open submenu (ms)"),m.OpenDelay,0,3000,n=>m.OpenDelay=n);
        Range(T("Zamknięcie przy zmianie pozycji (ms)","Close on row change (ms)"),l.MenuSwitchDelay,100,3000,n=>l.MenuSwitchDelay=n);
        TitleRow(T("Animacje","Animations"));
        Toggle(T("Płynne pojawianie się podmenu","Fade in submenus"),m.Fade,v=>m.Fade=v);
    }
    void CommandPage()
    {
        var order=l.Menu.Commands;
        Hint(T("Zaznacz polecenia dostępne po kliknięciu skrótu prawym przyciskiem. Strzałki zmieniają kolejność.",
            "Select shortcut context commands. Use the arrows to reorder them."));
        foreach(string key in order.Concat(MenuPreferences.Defaults).Distinct().ToList())
        {
            int i=order.IndexOf(key);
            var row=new DockPanel();
            void Move(int delta)
            {
                if(i<0 || i+delta<0 || i+delta>=order.Count)return;
                (order[i],order[i+delta])=(order[i+delta],order[i]);
                RefreshPage();
            }
            foreach(int delta in new[]{1,-1})
            {
                var button=Btn(delta==1?"↓":"↑",()=>Move(delta));
                button.IsEnabled=i>=0 && i+delta>=0 && i+delta<order.Count;
                DockPanel.SetDock(button,Dock.Right);row.Children.Add(button);
            }
            var check=new CheckBox{Content=MenuPreferences.Caption(key),IsChecked=i>=0,VerticalAlignment=VerticalAlignment.Center};
            check.Click+=(_,_)=>{if(i>=0)order.Remove(key);else order.Add(key);RefreshPage();};
            row.Children.Add(check);Body.Children.Add(row);
        }
        Actions(Btn(T("Przywróć polecenia","Restore commands"),()=>{l.Menu.Commands=[..MenuPreferences.Defaults];RefreshPage();}));
    }
    void TipPage()
    {
        Toggle(Get("Podpowiedzi przy skrótach"),l.Tips,v=>l.Tips=v);
        Toggle(T("Pokaż ikonę, opis i lokalizację","Show icon, description and location"),l.Menu.RichTips,v=>l.Menu.RichTips=v);
        Range(T("Opóźnienie (ms)","Delay (ms)"),l.Menu.TipDelay,0,10000,n=>l.Menu.TipDelay=n);
        Hint(T("Własny tekst i opóźnienie ustawisz w oknie właściwości skrótu.","Edit custom text and delay in shortcut properties."));
    }
    void MousePage()
    {
        Toggle(T("Zablokuj układ paska i menu","Lock toolbar and menu layout"),l.Menu.Locked,v=>l.Menu.Locked=v);
        Range(Get("Rozwijanie przy przeciąganiu (ms)"),l.MenuHoverDelay,100,1800,n=>l.MenuHoverDelay=n);
        Hint(T("Przeciągnij, aby przenieść pozycję. Przytrzymaj Ctrl podczas przeciągania, aby ją skopiować. Akcje przycisków myszy znajdziesz we właściwościach skrótu.",
            "Drag to move an item. Hold Ctrl while dragging to copy it. Set mouse actions in shortcut properties."));
        Actions(Btn(pages[10],()=>Navigate(10)));
    }
    void VirtualPage()
    {
        Hint(T("Wybierz grupę docelową. Zawartość folderu zostanie wczytana podczas otwierania menu.","Select a destination group. Folder contents load when you open the menu."));
        if(b.Groups.Count==0){Actions(Btn(Get("+ Nowa grupa"),()=>{b.Groups.Add(new(Get("Nowa grupa"),[]));RefreshPage();}));return;}
        int selected=Math.Clamp(group,0,b.Groups.Count-1);
        Choose(Get("Miejsce na pasku"),b.Groups.Select(x=>x.Name).ToArray(),selected,i=>selected=i);
        void Insert(FolderLink item)
        {
            b.Groups[selected].Folders.Add(item);
            l.Opt("Grupy").Enabled=true;
            group=selected;branch.Clear();Changed();Navigate(4);
        }
        string[] labels=[T("Panel sterowania","Control Panel"),T("Drukarki","Printers"),T("Sieć","Network"),T("Ten komputer","This PC")];
        int i=0;
        foreach(string path in Strip.SystemFolders.Keys)
        {
            string label=labels[i++];
            Actions(Btn(label,()=>Insert(new(label,path,true))));
        }
        Actions(Btn(T("Folder lokalny lub sieciowy…","Local or network folder…"),()=>{
            var d=new Microsoft.Win32.OpenFolderDialog();
            if(d.ShowDialog(this)==true)Insert(Strip.NewLink(d.FolderName));
        }));
    }
    void Maintenance()
    {
        Hint(T("Sprawdzanie obejmuje zapisane skróty bieżącego paska. Zaznacz pozycje do odpięcia i zatwierdź zmiany przyciskiem Zastosuj.",
            "Checks saved shortcuts on this toolbar. Select entries to unpin, then click Apply to save changes."));
        var selected=new List<(List<FolderLink> list,FolderLink item)>();
        Actions(Btn(T("Sprawdź ponownie","Rescan"),()=>Page()),
            Btn(T("Odepnij zaznaczone","Unpin selected"),()=>{
                if(selected.Count==0 || !Confirm(T("Odpiąć zaznaczone skróty?","Unpin selected shortcuts?")))return;
                foreach(var (list,item) in selected)list.Remove(item);
                RefreshPage();
            }));
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sections=b.Groups.SelectMany(x=>Strip.Branches(x.Name,x.Folders)).Prepend((Get("Przypięte skróty"),b.Pins));
        foreach(var (name,list) in sections)
        {
            TitleRow(name);
            foreach(var item in list.Where(x=>x.Children==null&&!x.Divider))
            {
                string path=Strip.TargetPath(item.Path,out var args);
                bool special=Strip.Web(path)||Strip.SystemFolders.ContainsKey(path);
                bool exists=special || File.Exists(path)||Directory.Exists(path);
                bool offline=!exists && !Directory.Exists(Path.GetPathRoot(path));
                bool duplicate=!seen.Add(path+"\n"+(string.IsNullOrWhiteSpace(item.Arguments)?args:item.Arguments)+"\n"+item.WorkingFolder+"\n"+item.Elevated);
                string status=offline?T("Niedostępny","Offline"):!exists?T("Uszkodzony","Broken"):
                    duplicate?T("Duplikat","Duplicate"):special?T("Odnośnik","Link"):T("Dostępny","Available");
                var check=new CheckBox{Content=item.Name+"  ·  "+status,ToolTip=path,Margin=new Thickness(3,8,7,5),
                    Foreground=Paint(offline?0x966000:!exists?0xAC2424:duplicate?0x1555A0:0x007568)};
                check.Click+=(_,_)=>{if(check.IsChecked==true)selected.Add((list,item));else selected.Remove((list,item));};
                void Replace(string? replacement)
                {
                    if(replacement==null)return;
                    list[list.IndexOf(item)]=ReplaceFile(item,replacement);
                    RefreshPage();
                }
                Actions(check,Btn(Get("Wskaż inny plik…"),()=>Replace(PickReplacement())),
                    Btn(T("Szukaj w menu Start…","Find in Start…"),()=>Replace(SelectProgram(item.Name))));
            }
        }
    }
}
