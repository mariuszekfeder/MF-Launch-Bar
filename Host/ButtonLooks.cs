public record ButtonLook
{
    public string Name {get;set;}="";
    public string Tip {get;set;}="";
    public bool Label {get;set;}
    public int Size {get;set;}=24;
    public byte[]? Image {get;set;}
    public LabelFont? Font {get;set;}
    public int? Background {get;set;}
    public int? Ink {get;set;}
    public int Hover {get;set;}
    public int Left {get;set;}
    public int Middle {get;set;}=1;
    public int? MenuColor {get;set;}
    public int MenuPoints {get;set;}
}
sealed partial class Strip
{
    bool mainBound;
    static ButtonLook? copiedLook;
    static string LookKey(Button btn)=>btn.Tag switch{FolderGroup g=>"g:"+g.BarId,FolderLink p=>"p:"+p.BarId,string id=>id,_=>""};
    bool CanHover(Button btn)=>btn.Tag is DriveSpace || (l.ButtonLooks.GetValueOrDefault(LookKey(btn))?.Hover switch{
        1=>true,2=>false,_=>l.Menu.GroupHover && btn.Tag is not "main"});
    void ApplyLook(Button btn,ButtonLook look,string glyph)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        int size=Math.Clamp(look.Size,12,96);
        if(look.Image!=null || glyph=="")
            row.Children.Add(Icon(btn.Tag is FolderLink f?f.Path:"",btn.Tag is not FolderLink,size,look.Image,l.ShortcutArrows));
        else row.Children.Add(new TextBlock{Text=glyph,FontSize=size,VerticalAlignment=VerticalAlignment.Center});
        if(look.Label)row.Children.Add(new TextBlock{Text=look.Name,Margin=new Thickness(6,0,2,0),VerticalAlignment=VerticalAlignment.Center});
        btn.Content=row;
        btn.ToolTip=l.Tips?(look.Tip.Length>0?look.Tip:look.Name):null;
        ApplyTypeface(btn,look.Font);
        if(look.Background is int bg)btn.Background=Paint(bg);
        if(look.Ink is int fg)btn.Foreground=Paint(fg);
    }
    void PersonalButton(Button btn,ButtonLook original,string glyph="")
    {
        var key=LookKey(btn);
        var stored=l.ButtonLooks.GetValueOrDefault(key);
        if(stored!=null){
            if(btn.Tag is FolderGroup or FolderLink){
                if(stored.Tip.Length>0 && l.Tips)btn.ToolTip=stored.Tip;
            }else if(key=="places")ApplyLook(btn,stored with{Name=original.Name,Image=original.Image,Label=original.Label,Font=original.Font},glyph);
            else ApplyLook(btn,stored,glyph);
        }
        var menu=btn.ContextMenu!;
        var edit=Add(menu,T("Właściwości przycisku…","Button properties…"),()=>EditLook(btn,original,glyph));
        menu.Items.Remove(edit);menu.Items.Insert(0,edit);
        if(btn.Tag is FolderLink)return;
        if(btn==settings && mainBound)return;
        if(btn==settings)mainBound=true;
        btn.MouseEnter+=(_,_)=>{if(CanHover(btn))WatchButton(btn);};
        btn.PreviewMouseDown+=(_,e)=>{
            if(Program.Editing || e.ChangedButton==MouseButton.Right)return;
            var behavior=l.ButtonLooks.GetValueOrDefault(key)??original;
            int action=e.ChangedButton==MouseButton.Middle?behavior.Middle:behavior.Left;
            if(action==0)return;
            e.Handled=true;
            if(action==1)EditLook(btn,original,glyph);
            if(action==2)Program.Edit(l);
            if(action==3)Show(btn,menu);
        };
    }
    void EditLook(Button btn,ButtonLook original,string glyph)
    {
        if(!Access.Check() || Program.Editing)return;
        string key=LookKey(btn);
        var value=(l.ButtonLooks.GetValueOrDefault(key)??original) with {};
        if(btn.Tag is FolderGroup or FolderLink)
            value=original with{Tip=btn.Tag is FolderLink?original.Tip:value.Tip,Hover=value.Hover,Middle=value.Middle,Left=value.Left,MenuColor=value.MenuColor,MenuPoints=value.MenuPoints};
        if(key=="places")value=value with{Name=original.Name,Image=original.Image,Label=original.Label,Font=original.Font};
        var body=new StackPanel{Margin=new Thickness(18)};
        var dialog=new Window{Title=T("Właściwości przycisku","Button properties")+" · "+original.Name,
            Width=490,Height=610,WindowStartupLocation=WindowStartupLocation.CenterScreen,Content=new ScrollViewer{Content=body}};
        var sample=new Button{Tag=btn.Tag,Margin=new Thickness(0,0,0,12),Padding=new Thickness(8),IsHitTestVisible=false};
        body.Children.Add(sample);
        void Draw(){
            sample.Background=Paint(value.Background??l.Background??0x163248);
            sample.Foreground=Paint(value.Ink??Ink(l));
            sample.FontFamily=SystemFonts.MessageFontFamily;sample.FontSize=13;sample.FontWeight=FontWeights.Normal;sample.FontStyle=FontStyles.Normal;
            ApplyLook(sample,value,glyph);
        }
        void Text(string caption,string start,Action<string> set){
            body.Children.Add(new TextBlock{Text=caption});
            var field=new TextBox{Text=start,Margin=new Thickness(0,3,0,7)};
            field.TextChanged+=(_,_)=>{set(field.Text);Draw();};body.Children.Add(field);
        }
        void Choice(string label,string[] options,int selected,Action<int> set){
            body.Children.Add(new TextBlock{Text=label});
            var field=new ComboBox{ItemsSource=options,SelectedIndex=selected,Margin=new Thickness(0,2,0,6)};
            field.SelectionChanged+=(_,_)=>set(field.SelectedIndex);body.Children.Add(field);
        }
        void RowButtons(params Button[] buttons){
            var row=new WrapPanel{Margin=new Thickness(0,4,0,4)};
            foreach(var button in buttons)row.Children.Add(button);
            body.Children.Add(row);
        }
        void Color(Action<int> set){
            using var d=new Forms.ColorDialog{FullOpen=true};
            if(d.ShowDialog()==Forms.DialogResult.OK){set(d.Color.ToArgb()&0xffffff);Draw();}
        }
        void PopulateFields(){
            body.Children.RemoveRange(1,body.Children.Count-1);
            Text(Get("Nazwa"),value.Name,x=>value.Name=x);
            Text(T("Podpowiedź","Tooltip"),value.Tip,x=>value.Tip=x);
            var label=new CheckBox{Content=T("Pokaż nazwę","Show label"),IsChecked=value.Label};
            label.Click+=(_,_)=>{value.Label=label.IsChecked==true;Draw();};body.Children.Add(label);
            var slider=new Slider{Minimum=12,Maximum=96,Value=value.Size,IsSnapToTickEnabled=true};
            var size=new TextBlock{Text=value.Size+" px"};
            slider.ValueChanged+=(_,_)=>{value.Size=(int)slider.Value;size.Text=value.Size+" px";Draw();};
            body.Children.Add(size);body.Children.Add(slider);
            RowButtons(Btn(T("Biblioteka ikon…","Icon library…"),()=>{if(Editor.PickIcon() is {} img){value.Image=img;Draw();}}),
                Btn(T("Czcionka…","Font…"),()=>{
                    using var d=new Forms.FontDialog{MinSize=6,MaxSize=56};
                    if(d.ShowDialog()==Forms.DialogResult.OK){value.Font=new(d.Font.Name,d.Font.SizeInPoints,d.Font.Style);Draw();}
                }),Btn(T("Tło","Background"),()=>Color(x=>value.Background=x)),Btn(T("Tekst","Text"),()=>Color(x=>value.Ink=x)));
            if(btn.Tag is not FolderLink || btn.Tag is FolderLink{Browse:true})
                Choice(T("Najazd","Hover"),[T("Jak na pasku","Inherit"),T("Otwórz","Open"),T("Wyłącz","Off")],value.Hover,x=>value.Hover=x);
            if(btn.Tag is not FolderLink){
                string[] actions=[T("Domyślne","Default"),T("Właściwości","Properties"),Get("Ustawienia"),T("Menu kontekstowe","Context menu"),T("Brak","None")];
                Choice(T("Lewy przycisk","Left click"),actions,value.Left,x=>value.Left=x);
                Choice(T("Środkowy przycisk","Middle click"),actions,value.Middle,x=>value.Middle=x);
            }
            if(btn.Tag is FolderGroup){
                RowButtons(Btn(T("Kolor tekstu menu","Menu text color"),()=>Color(x=>value.MenuColor=x)));
                Choice(T("Czcionka menu (pt)","Menu font (pt)"),[T("Domyślna","Default"),..Enumerable.Range(7,22).Select(x=>x.ToString())],
                    Math.Max(0,value.MenuPoints-6),x=>value.MenuPoints=x==0?0:x+6);
            }
            RowButtons(Btn(T("Kopiuj wygląd","Copy style"),()=>copiedLook=value with{}),
                Btn(T("Wklej wygląd","Paste style"),()=>{if(copiedLook is {} c){value=value with{Size=c.Size,Font=c.Font,Ink=c.Ink,Background=c.Background,MenuPoints=c.MenuPoints,MenuColor=c.MenuColor};PopulateFields();}}));
            RowButtons(Btn(T("Przywróć domyślne","Reset"),()=>{value=btn.Tag is FolderGroup or FolderLink?new(){Name=original.Name,Label=true,Size=b.FolderIconSize}:key=="places"?new(){Name=Get("Miejsca"),Label=true,Size=b.FolderIconSize}:original with{};PopulateFields();}),
                Btn(Get("Anuluj"),()=>dialog.Close()),Btn("OK",()=>{
                    if(string.IsNullOrWhiteSpace(value.Name))value.Name=original.Name;
                    if(btn.Tag is FolderGroup group && b.Groups.IndexOf(group) is int gi && gi>=0){
                        b.Groups[gi]=group with{Name=value.Name,IconPng=value.Image,ShowName=value.Label,Typeface=value.Font,Ink=value.Ink,Background=value.Background,Size=value.Size};
                        l.ButtonLooks[key]=new(){Tip=value.Tip,Left=value.Left,Middle=value.Middle,Hover=value.Hover,MenuColor=value.MenuColor,MenuPoints=value.MenuPoints};
                    }else if(btn.Tag is FolderLink link && b.Pins.IndexOf(link) is int pi && pi>=0){
                        b.Pins[pi]=link with{Name=value.Name,IconPng=value.Image,ViewMode=value.Label?1:2,Typeface=value.Font,Ink=value.Ink,Background=value.Background,Size=value.Size,Tip=value.Tip};
                        l.ButtonLooks[key]=new(){Hover=value.Hover};
                    }else{
                        if(key=="places"){l.PlacesName=value.Name;l.PlacesIcon=value.Image;l.PlacesLabel=value.Label;l.PlacesFont=value.Font;}
                        if(value==original)l.ButtonLooks.Remove(key);else l.ButtonLooks[key]=value;
                    }
                    dialog.Close();Program.SaveLater();
                }));
            Draw();
        }
        PopulateFields();dialog.ShowDialog();
    }
}