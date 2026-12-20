using Microsoft.Win32;

internal sealed class LinkDialog : Window
{
    internal static FolderLink? Edit(FolderLink link,int tab=0)
    {
        var dialog=new LinkDialog(link,tab);
        return dialog.ShowDialog()==true ? dialog.value : null;
    }
    FolderLink value;
    readonly TabControl tabs=new();
    StackPanel page=null!;
    void Tab(string title)
    {
        page=new StackPanel{Margin=new Thickness(16)};
        tabs.Items.Add(new TabItem{Header=title,Content=new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});
    }
    TextBox Field(string name,string? text,Action<string> set)
    {
        page.Children.Add(new TextBlock{Text=name,Margin=new Thickness(0,8,0,3)});
        var box=new TextBox{Text=text??"",Padding=new Thickness(6),TextWrapping=TextWrapping.Wrap};
        box.TextChanged+=(_,_)=>set(box.Text);
        page.Children.Add(box);
        return box;
    }
    void Choice(string name,int current,Action<int> set)
    {
        page.Children.Add(new TextBlock{Text=name,Margin=new Thickness(0,12,0,4)});
        var combo=new ComboBox{ItemsSource=new[]{T("Brak","None"),Get("Otwórz"),T("Uruchom jako administrator","Run as administrator"),
            T("Pokaż lokalizację programu","Show target location"),T("Właściwości skrótu","Shortcut properties")},SelectedIndex=current,Padding=new Thickness(6)};
        combo.SelectionChanged+=(_,_)=>set(combo.SelectedIndex);
        page.Children.Add(combo);
    }
    void Toggle(string name,bool state,Action<bool> set)
    {
        var check=new CheckBox{Content=name,IsChecked=state,Margin=new Thickness(0,9,0,6)};
        check.Click+=(_,_)=>set(check.IsChecked==true);
        page.Children.Add(check);
    }
    void Button(string text,Action click)
    {
        var button=Btn(text,click);
        button.HorizontalAlignment=HorizontalAlignment.Left;
        button.Margin=new Thickness(0,5,0,2);
        page.Children.Add(button);
    }
    internal LinkDialog(FolderLink link,int tab)
    {
        value=link;
        Title=T("Właściwości skrótu","Shortcut properties")+" · "+link.Name;
        Width=760; Height=545; MaxWidth=SystemParameters.WorkArea.Width; MaxHeight=SystemParameters.WorkArea.Height;
        WindowStartupLocation=WindowStartupLocation.CenterScreen; FontSize=14;
        var panel=new DockPanel{Margin=new Thickness(15)};
        Content=panel;
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        DockPanel.SetDock(buttons,Dock.Bottom);
        panel.Children.Add(buttons);panel.Children.Add(tabs);
        Tab(Get("Ogólne"));
        Field(Get("Nazwa"),link.Name,s=>value=value with{Name=s});
        var target=Field(T("Program, plik lub adres URL","Program, file or URL"),link.Path,s=>value=value with{Path=s});
        var location=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,7,0,2),Foreground=Paint(0x35636A)};
        page.Children.Add(location);
        void TargetInfo()
        {
            string actual=Strip.TargetPath(target.Text,out var args);
            location.Text=actual==target.Text?"":T("Cel skrótu · ","Shortcut target · ")+actual+" "+args;
        }
        TargetInfo();
        target.LostFocus+=(_,_)=>TargetInfo();
        Button(Get("Wskaż inny plik…"),()=>{if(Editor.PickReplacement() is string path){target.Text=path;TargetInfo();}});
        Field(T("Opis","Description"),link.Description,s=>value=value with{Description=s});
        Tab(Get("Uruchamianie"));
        Field(T("Argumenty","Arguments"),link.Arguments,s=>value=value with{Arguments=s});
        var working=Field(T("Katalog roboczy","Working directory"),link.WorkingFolder,s=>value=value with{WorkingFolder=s});
        Button(Get("Folder…"),()=>{var d=new OpenFolderDialog();if(d.ShowDialog(this)==true)working.Text=d.FolderName;});
        Toggle(T("Uruchom jako administrator","Run as administrator"),link.Elevated,x=>value=value with{Elevated=x});
        Tab(Get("Wygląd"));
        Toggle(T("Pokaż nazwę","Show name"),!link.IconOnly,x=>value=value with{IconOnly=!x,ViewMode=x?1:2});
        var size=Field(T("Rozmiar ikony w px (0 = domyślny)","Icon size in pixels (0 = default)"),link.Size.ToString(),s=>{
            if(int.TryParse(s,out int n))value=value with{Size=Math.Clamp(n,0,96)};
        });
        Button(T("Czcionka…","Font…"),()=>{
            using var d=new Forms.FontDialog{MinSize=6,MaxSize=56};
            if(value.Typeface is {} f)d.Font=new System.Drawing.Font(f.Name,f.Points,f.Style);
            if(d.ShowDialog()==Forms.DialogResult.OK)value=value with{Typeface=new(d.Font.Name,d.Font.Size,d.Font.Style),Font=null};
        });
        void Color(bool ink)
        {
            using var dialog=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.Color.FromArgb((ink?value.Ink:value.Background)??0)};
            if(dialog.ShowDialog()==Forms.DialogResult.OK)value=ink?value with{Ink=dialog.Color.ToArgb()}:value with{Background=dialog.Color.ToArgb()};
        }
        Button(Get("Kolor napisu"),()=>Color(true));
        Button(Get("Kolor tła"),()=>Color(false));
        Button(Get("Trzy stany PNG…"),()=>{if(Editor.SelectPicture(true) is {} data)value=value with{States=data};});
        Button(Get("Dziedzicz wygląd"),()=>{size.Text="0";value=value with{Background=null,Ink=null,Typeface=null,Font=null,States=null,ViewMode=0,IconOnly=false};});
        Tab(T("Ikona","Icon"));
        var image=UI.Icon(link.Path,Directory.Exists(link.Path),72,link.IconPng);
        page.Children.Add(image);
        void SetIcon(byte[]? bytes)
        {
            value=value with{IconPng=bytes};
            image.Source=UI.Icon(value.Path,Directory.Exists(value.Path),72,bytes).Source;
        }
        Button(Get("Zmień ikonę…"),()=>{if(Editor.PickIcon() is {} bytes)SetIcon(bytes);});
        Button(T("Wybierz ikonę z EXE lub DLL…","Choose icon from EXE or DLL…"),()=>{
            var d=new OpenFileDialog{Filter="EXE / DLL|*.exe;*.dll"};
            if(d.ShowDialog(this)!=true)return;
            var file=new System.Text.StringBuilder(d.FileName,32768);
            int index=0;
            if(PickIconDlg(new WindowInteropHelper(this).Handle,file,file.Capacity,ref index)==0)return;
            var handle=ExtractIcon(0,Environment.ExpandEnvironmentVariables(file.ToString()),(uint)index);
            if(handle==0 || handle==1)return;
            try
            {
                var png=new PngBitmapEncoder();
                png.Frames.Add(BitmapFrame.Create(Imaging.CreateBitmapSourceFromHIcon(handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions())));
                using var buffer=new MemoryStream();
                png.Save(buffer);
                var data=buffer.ToArray();
                MyIcons.Store(System.IO.Path.GetFileName(file.ToString())+" #"+index,data);
                SetIcon(data);
            }
            finally{DestroyIcon(handle);}
        });
        Button(T("Przywróć oryginalną ikonę","Restore original icon"),()=>SetIcon(null));
        Tab(T("Zachowanie","Behavior"));
        Choice(T("Lewy przycisk","Left click"),link.LeftAction,n=>value=value with{LeftAction=n});
        Choice(T("Środkowy przycisk","Middle click"),link.MiddleAction,n=>value=value with{MiddleAction=n});
        Choice(T("Dwuklik","Double click"),link.DoubleAction,n=>value=value with{DoubleAction=n});
        Tab(T("Podpowiedź","Tooltip"));
        Field(T("Tekst podpowiedzi","Tooltip text"),link.Tip,s=>value=value with{Tip=s});
        Field(T("Opóźnienie w ms (−1 = z ustawień paska)","Delay in ms (−1 = toolbar setting)"),link.TipDelay.ToString(),s=>{
            if(int.TryParse(s,out int n))value=value with{TipDelay=Math.Clamp(n,-1,10000)};
        });
        Tab(T("Widoczność","Visibility"));
        Field(Get("Widoczne w aplikacjach"),link.Apps,s=>value=value with{Apps=s});
        page.Children.Add(new TextBlock{Text=Get("Puste pole oznacza zawsze. Wpisz nazwy procesów, np. AIMP, Code. Użyj +AIMP, aby wystarczyło działanie programu w tle."),TextWrapping=TextWrapping.Wrap});
        tabs.SelectedIndex=tab;
        buttons.Children.Add(Btn(T("Testuj uruchomienie","Test launch"),()=>Strip.Launch(value)));
        buttons.Children.Add(Btn(Get("Anuluj"),Close));
        buttons.Children.Add(Btn("OK",()=>{
            if(string.IsNullOrWhiteSpace(value.Name) || !Strip.ValidPath(value.Path))
                throw new InvalidDataException(T("Podaj nazwę i pełną ścieżkę lub adres HTTP/HTTPS.","Enter a name and a full path or HTTP/HTTPS URL."));
            if(value.Path!=link.Path)value=value with{Path=StoredShortcut.Keep(value.Path),Tlb=false,Browse=Directory.Exists(value.Path)&&link.Browse};
            DialogResult=true;
        }));
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int PickIconDlg(nint owner,System.Text.StringBuilder path,int length,ref int index);
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern nint ExtractIcon(nint owner,string path,uint index);
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
}
