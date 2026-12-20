public class DesktopOptions
{
    public int Position {get;set;}
    public int Width {get;set;}=212;
    public bool Count {get;set;}
    public bool Separate {get;set;}
    public bool Indicators {get;set;}
    public bool Reuse {get;set;}
    public int Dot {get;set;}=7;
    public int Active {get;set;}=0x44afff;
    public int Running {get;set;}=0x4adb83;
    public int Minimized {get;set;}=0xffaa44;
    public int Broken {get;set;}=0xf45555;
}
sealed partial class Strip
{
    static string? ImagePath(int pid)=>LocalPrograms.ImagePath(pid);
    record WindowState(nint Handle,string? Path,bool Minimized,bool Active);
    List<WindowState> snapshot=[];
    long scanned=-10000;
    List<WindowState> Scan(){
        if(Environment.TickCount64-scanned<750)return snapshot;
        var active=GetForegroundWindow();
        var paths=new Dictionary<int,string?>();
        snapshot.Clear();
        foreach(var w in WindowRows()){
            if(!paths.TryGetValue(w.pid,out var path))paths[w.pid]=path=ImagePath(w.pid);
            snapshot.Add(new(w.h,path,IsIconic(w.h),active==w.h));
        }
        scanned=Environment.TickCount64;
        return snapshot;
    }
    WindowState? FindWindow(string path)=>Scan().Where(w=>string.Equals(w.Path,path,StringComparison.OrdinalIgnoreCase)).OrderByDescending(w=>w.Active).ThenBy(w=>w.Minimized).FirstOrDefault();
    bool SwitchExisting(FolderLink link){
        if(!l.Desktop.Reuse || link.Elevated || !string.IsNullOrWhiteSpace(link.Arguments))return false;
        string path=TargetPath(link.Path,out var args);
        if(args.Length>0 || !path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return false;
        scanned=-10000;
        if(FindWindow(path) is not {} w)return false;
        if(w.Minimized)ShowWindowAsync(w.Handle,9);
        SetForegroundWindow(w.Handle);return true;
    }
    readonly Dictionary<FrameworkElement,Action> monitors=[];
    readonly DispatcherTimer monitorTimer=new(){Interval=TimeSpan.FromSeconds(1)};
    void MonitorView(FrameworkElement element,Action render){
        element.Loaded+=(_,_)=>{monitors[element]=render;render();monitorTimer.Start();};
        element.Unloaded+=(_,_)=>{monitors.Remove(element);if(monitors.Count==0)monitorTimer.Stop();};
    }
    void WindowCount(Button button){
        if(!l.Desktop.Count)return;
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        var old=button.Content;button.Content=null;
        row.Children.Add(old as UIElement??new TextBlock{Text=old?.ToString()});
        var badge=new TextBlock{FontSize=12,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,0,0)};
        row.Children.Add(badge);button.Content=row;
        MonitorView(button,()=>badge.Text=Scan().Count.ToString());
    }
    void InstallStatus(Control control,FolderLink link){
        if(!l.Desktop.Indicators || link.Children!=null || link.Browse || !Path.IsPathFullyQualified(link.Path) || link.Path.StartsWith(@"\\"))return;
        var mark=new Border{VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Right,CornerRadius=new CornerRadius(10),IsHitTestVisible=false};
        var grid=new Grid();
        if(control is Button btn && btn.Content is UIElement content){btn.Content=null;grid.Children.Add(content);btn.Content=grid;}
        else if(control is MenuItem item && item.Icon is UIElement icon){item.Icon=null;grid.Children.Add(icon);item.Icon=grid;}
        else return;
        grid.Children.Add(mark);
        var path=TargetPath(link.Path);
        int? last=null;
        MonitorView(mark,()=>{
            var d=l.Desktop;
            mark.Width=mark.Height=Math.Clamp(d.Dot,3,16);
            var app=path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?FindWindow(path):null;
            int? color=!Path.Exists(link.Path) || (Path.IsPathFullyQualified(path) && !Path.Exists(path))?d.Broken:
                app==null?null:app.Active?d.Active:app.Minimized?d.Minimized:d.Running;
            if(color!=last){last=color;mark.Background=color.HasValue?Paint(color.Value):null;}
        });
    }
}
public partial class Editor
{
    void DesktopPage(){
        var d=l.Desktop;
        Choose(T("Miniatury okien","Window thumbnails"),[T("U góry","Top"),Get("Lewa"),Get("Prawa"),T("Wyłączone","Disabled")],d.Position,n=>d.Position=n);
        Range(T("Szerokość miniatury","Thumbnail width"),d.Width,120,420,n=>d.Width=n);
        Toggle(T("Licznik okien","Window count"),d.Count,x=>d.Count=x);
        Toggle(T("Oddziel zminimalizowane okna","Separate minimized windows"),d.Separate,x=>d.Separate=x);
        Toggle(T("Przełącz do działającego programu","Switch to running app"),d.Reuse,x=>d.Reuse=x);
        Toggle(T("Wskaźniki stanu skrótów","Shortcut status indicators"),d.Indicators,x=>d.Indicators=x);
        Range(T("Rozmiar wskaźnika","Indicator size"),d.Dot,3,16,n=>d.Dot=n);
        ColorBox(T("Aktywne","Active"),d.Active,n=>d.Active=n);
        ColorBox(T("Uruchomione","Running"),d.Running,n=>d.Running=n);
        ColorBox(T("Zminimalizowane","Minimized"),d.Minimized,n=>d.Minimized=n);
        ColorBox(T("Brak pliku","Missing file"),d.Broken,n=>d.Broken=n);
        Hint(T("Kliknij przycisk na pasku prawym przyciskiem myszy i wybierz Właściwości przycisku, aby zmienić ikonę i nazwę.","Right-click a toolbar button and choose Button properties to change its icon and name."));
    }
}