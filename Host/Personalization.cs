using Microsoft.Win32;

public partial class Editor
{
    readonly List<string> branch=[];
    internal static byte[]? SelectPicture(bool states)
    {
        var dialog=new OpenFileDialog{Filter="PNG|*.png"};
        if(dialog.ShowDialog()!=true)return null;
        if(new FileInfo(dialog.FileName).Length>8000000) throw new IOException(UiText.Get("Limit grafiki to 8 MB."));
        var data=File.ReadAllBytes(dialog.FileName);
        var bmp=Decode(data);
        if(states && bmp.PixelHeight%3!=0) throw new IOException(UiText.Get("Umieść trzy obrazy tej samej wysokości jeden pod drugim."));
        return data;
    }
    void LabelPicker(LabelFont? selected, string? legacy, Action<LabelFont?> set)
    {
        TitleRow(UiText.Get("Czcionka napisu"));
        Fonts(selected?.Name ?? legacy ?? l.MenuFont, Math.Clamp(selected?.Points ?? (float)l.MenuPoints,6,56),
            selected?.Style ?? System.Drawing.FontStyle.Regular, (name,pt,style)=>set(new LabelFont(name,pt,style)));
        if(selected!=null || legacy!=null)
            Actions(Btn(UiText.Get("Przywróć domyślną czcionkę"),()=>{set(null);RefreshPage();}));
    }
    void VisualOptions(int size,int? bg,int? ink,LabelFont? selected,string? font,byte[]? states,string? apps,
        Action<int> resize,Action<int?> paint,Action<int?> color,Action<LabelFont?> face,Action<byte[]?> sprite,Action<string> rules)
    {
        LabelPicker(selected,font,face);
        Range(UiText.Get("Ikona (0 = domyślna)"),size,0,96,resize);
        ColorBox(UiText.Get("Kolor tła"),bg??0x174863,v=>paint(v));
        ColorBox(UiText.Get("Kolor napisu"),ink??Ink(l),v=>color(v));
        Actions(Btn(states==null?UiText.Get("Trzy stany PNG…"):UiText.Get("Zmień trzy stany…"),()=>{
            if(SelectPicture(true) is byte[] data) {sprite(data);RefreshPage();}
        }),Btn(UiText.Get("Dziedzicz wygląd"),()=>{resize(0);paint(null);color(null);face(null);sprite(null);RefreshPage();}));
        Hint(UiText.Get("PNG od góry: zwykły, wskazany, wciśnięty."));
        TextField(UiText.Get("Widoczne w aplikacjach"),apps,rules);
        Hint(UiText.Get("Puste pole oznacza zawsze. Wpisz nazwy procesów, np. AIMP, Code. Użyj +AIMP, aby wystarczyło działanie programu w tle."));
    }
    void CustomizeGroup(FolderGroup original,Action<Func<FolderGroup,FolderGroup>> change)
    {
        var g=original;
        Choose(UiText.Get("Kolumny menu"),[UiText.Get("Automatycznie według podziałów"),"2","3","4","5","6"],g.Columns-1,v=>change(x=>x with{Columns=v+1}));
        Choose(T("Widok pozycji","Item view"),[T("Mieszany","Mixed"),T("Lista","List"),Get("Tylko ikony w menu"),T("Miniatury","Thumbnails")],
            g.IconOnly?2:g.ViewMode,v=>change(x=>x with{ViewMode=v,IconOnly=false}));
        Actions(Btn(UiText.Get("Tło menu PNG…"),()=>{if(SelectPicture(false) is byte[] data){change(x=>x with{Wallpaper=data});RefreshPage();}}),
            Btn(UiText.Get("Usuń tło menu"),()=>{change(x=>x with{Wallpaper=null});RefreshPage();}));
        VisualOptions(g.Size,g.Background,g.Ink,g.Typeface,g.Font,g.States,g.Apps,
            v=>change(x=>x with{Size=v}),v=>change(x=>x with{Background=v}),v=>change(x=>x with{Ink=v}),
            v=>change(x=>x with{Font=null,Typeface=v}),v=>change(x=>x with{States=v}),v=>change(x=>x with{Apps=v}));
    }
    void CustomizeLink(FolderLink item,Action<Func<FolderLink,FolderLink>> change)
    {
        Toggle(UiText.Get("Tylko ikona"),item.IconOnly,v=>change(x=>x with{IconOnly=v,ViewMode=v?2:1}));
        if(group>=0) Toggle(UiText.Get("Rozpocznij nową kolumnę"),item.BreakBefore,v=>change(x=>x with{BreakBefore=v}));
        VisualOptions(item.Size,item.Background,item.Ink,item.Typeface,item.Font,item.States,item.Apps,
            v=>change(x=>x with{Size=v}),v=>change(x=>x with{Background=v}),v=>change(x=>x with{Ink=v}),
            v=>change(x=>x with{Font=null,Typeface=v}),v=>change(x=>x with{States=v}),v=>change(x=>x with{Apps=v}));
    }
    void SectionOptions()
    {
        TitleRow(UiText.Get("Menu i podmenu"));
        Toggle(UiText.Get("Zawijaj długie nazwy"),l.WrapLabels,v=>l.WrapLabels=v);
        ColorBox(UiText.Get("Podświetlenie pozycji"),l.Highlight,v=>l.Highlight=v);
        Toggle(UiText.Get("Rozmycie Acrylic (eksperymentalne)"),l.Acrylic,v=>l.Acrylic=v);
        Hint(UiText.Get("Efekt zależy od kompozycji pulpitu Windows i wymaga częściowo przezroczystego tła."));
    }
}
