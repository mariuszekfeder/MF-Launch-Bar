using System.Windows.Controls.Primitives;
using System.Text.RegularExpressions;

public class MenuPreferences
{
    public int LeaveMs {get;set;}=500;
    public int SwitchMs {get;set;}=150;
    public int GraceMs {get;set;}=700;
    public bool Locked {get;set;}
    public bool GroupHover {get;set;}=true;
    public int HoverMs {get;set;}=600;
    public bool DriveMenu {get;set;}=true;
    public bool DriveHover {get;set;}=true;
    public List<string> HiddenTools {get;set;}=[];
    public List<string> Favorites {get;set;}=[];
    public Dictionary<string,int> Widths {get;set;}=[];
    public Dictionary<string,int> Gaps {get;set;}=[];
    public int OpenDelay {get;set;}=300;
    public int Gap {get;set;}=-2;
    public int Spacing {get;set;}=6;
    public int Width {get;set;}=215;
    public int Height {get;set;}=620;
    public int Line {get;set;}=1;
    public int Transparency {get;set;}
    public int TipDelay {get;set;}=500;
    public bool KeepOpen {get;set;}
    public bool ClickOutside {get;set;}=true;
    public bool Fit {get;set;}=true;
    public bool Fade {get;set;}
    public bool Clean {get;set;}=true;
    public bool Search {get;set;}=true;
    public bool RichTips {get;set;}=true;
    public List<string> Commands {get;set;}=[..Defaults];
    public static string[] Defaults => ["open","admin","locate","cut","copy","paste","move","send","duplicate","rename","style","properties","pin","repair","remove","explore","system"];
    public static string Caption(string key)=>key switch{
        "open"=>Get("Otwórz"),"admin"=>T("Uruchom jako administrator","Run as administrator"),
        "locate"=>T("Otwórz lokalizację programu","Open target location"),
        "cut"=>T("Wytnij","Cut"),"copy"=>T("Kopiuj","Copy"),"paste"=>T("Wklej","Paste"),
        "move"=>T("Przenieś do","Move to"),"send"=>T("Kopiuj do","Copy to"),
        "duplicate"=>T("Utwórz duplikat","Duplicate"),"rename"=>T("Zmień nazwę","Rename"),
        "style"=>Get("Wygląd"),"properties"=>T("Właściwości skrótu…","Shortcut properties…"),
        "pin"=>T("Przypnij do paska","Pin to toolbar"),"repair"=>Get("Wskaż inny plik…"),
        "remove"=>Get("Odepnij skrót"),"explore"=>Get("Pokaż w Eksploratorze"),
        "system"=>Get("Menu systemowe Windows…"),_=>key};
}
sealed partial class Strip
{
    internal static bool Web(string path)=>Uri.TryCreate(path,UriKind.Absolute,out var uri) && uri.Scheme is "http" or "https";
    internal static bool ValidPath(string path)=>Path.IsPathFullyQualified(path)||Web(path)||SystemFolders.ContainsKey(path);
    internal static string CleanName(string path)
    {
        string name=Path.GetFileName(path);
        if(Directory.Exists(path))return name.Length==0?path:name;
        var clean=Regex.Replace(name,@"(?i)\.(lnk|url|appref-ms|exe)$","").Trim();
        clean=Regex.Replace(clean,@"(?i)\s+[-–—]\s*(skrót|shortcut)$","").TrimEnd();
        clean=Regex.Replace(clean,@"(?i)\.exe$","");
        return clean.Length==0?name:clean;
    }
    internal static FolderLink NewLink(string path,bool clean=true) =>
        new(clean?CleanName(path):Path.GetFileName(path),StoredShortcut.Keep(path),Directory.Exists(path));
    internal static FolderLink Duplicate(FolderLink item)=>item with{
        BarId=Guid.NewGuid().ToString("N"),Children=item.Children?.Select(Duplicate).ToList()};
    internal static string TargetPath(string path) => TargetPath(path,out _);
    internal static string TargetPath(string path,out string arguments)
    {
        arguments="";
        if(!path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)||!File.Exists(path))return path;
        object? shell=null,shortcut=null;
        try
        {
            shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!);
            shortcut=((dynamic)shell!).CreateShortcut(path);
            string target=((dynamic)shortcut).TargetPath;
            arguments=((dynamic)shortcut).Arguments??"";
            return string.IsNullOrEmpty(target)?path:Environment.ExpandEnvironmentVariables(target);
        }
        catch(COMException){return path;}
        finally
        {
            if(shortcut!=null)Marshal.ReleaseComObject(shortcut);
            if(shell!=null)Marshal.ReleaseComObject(shell);
        }
    }
    internal static void Launch(FolderLink link,bool admin=false)
    {
        if(link.Divider || link.Children!=null)return;
        if(SystemFolders.ContainsKey(link.Path)){Open("explorer.exe",link.Path);return;}
        string file=link.Path;
        string arguments=link.Arguments??"";
        if(!string.IsNullOrWhiteSpace(link.WorkingFolder) || !string.IsNullOrWhiteSpace(link.Arguments))
        {
            string target=TargetPath(link.Path,out var embedded);
            if(target!=link.Path && File.Exists(target))
            {
                file=target;
                if(string.IsNullOrWhiteSpace(arguments))arguments=embedded;
            }
        }
        var start=new ProcessStartInfo(file,arguments){UseShellExecute=true};
        if(!string.IsNullOrWhiteSpace(link.WorkingFolder))start.WorkingDirectory=link.WorkingFolder;
        if(admin||link.Elevated)start.Verb="runas";
        Process.Start(start)?.Dispose();
    }
    static void Locate(string path)=>Open("explorer.exe","/select,\""+TargetPath(path)+"\"");
    void Execute(FolderLink link,int action)
    {
        Safe(()=>{
            switch(action)
            {
                case 1: if(!SwitchExisting(link))Launch(link);break;
                case 2: Launch(link,true);break;
                case 3: Locate(link.Path);break;
                case 4:
                    if(l.Menu.Locked || !Access.Check())return;
                    foreach(var list in Lists(b))
                    {
                        int i=list.FindIndex(x=>x.BarId==link.BarId);
                        if(i<0)continue;
                        if(LinkDialog.Edit(link) is {} next){list[i]=next;Program.SaveLater();}
                        return;
                    }
                    break;
            }
        });
    }
    readonly Dictionary<Control,DispatcherTimer> pendingClicks=[];
    void Activate(Control control,FolderLink link)
    {
        if(link.DoubleAction==0){Execute(link,link.LeftAction);return;}
        if(pendingClicks.Remove(control,out var first))
        {
            first.Stop();
            Execute(link,link.DoubleAction);
            if(!l.Menu.KeepOpen && control is MenuItem row)CloseParent(row);
            return;
        }
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(Forms.SystemInformation.DoubleClickTime)};
        pendingClicks[control]=timer;
        timer.Tick+=(_,_)=>{
            timer.Stop();pendingClicks.Remove(control);Execute(link,link.LeftAction);
            if(!l.Menu.KeepOpen && control is MenuItem item)CloseParent(item);
        };
        timer.Start();
    }
    static void CloseParent(MenuItem item)
    {
        ItemsControl? parent=item;
        while(parent is MenuItem node)parent=ItemsControl.ItemsControlFromItemContainer(node);
        if(parent is ContextMenu root)root.IsOpen=false;
    }
    void ConfigureLink(Control control,FolderLink link)
    {
        if(link.Children!=null)return;
        control.DataContext=link;
        if(control is MenuItem row && link.DoubleAction!=0)row.StaysOpenOnClick=true;
        control.MouseDown+=(_,e)=>{
            if(e.Handled || e.ChangedButton!=MouseButton.Middle || link.MiddleAction==0)return;
            e.Handled=true;
            Execute(link,link.MiddleAction);
        };
        if(!l.Tips){control.ToolTip=null;return;}
        ToolTipService.SetInitialShowDelay(control,Math.Clamp(link.TipDelay<0?l.Menu.TipDelay:link.TipDelay,0,10000));
        control.ToolTip=link.Tip??link.Name;
        if(!l.Menu.RichTips)return;
        control.ToolTipOpening+=(_,_)=>{
            var panel=new StackPanel{MaxWidth=440};
            var title=new StackPanel{Orientation=Orientation.Horizontal};
            title.Children.Add(Icon(link.Path,Directory.Exists(link.Path),24,link.IconPng));
            title.Children.Add(new TextBlock{Text=link.Name,Margin=new Thickness(7,3,0,0),FontWeight=FontWeights.Bold});
            panel.Children.Add(title);
            foreach(string? text in new[]{link.Tip,link.Description,TargetPath(link.Path)})
                if(!string.IsNullOrWhiteSpace(text))panel.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});
            control.ToolTip=panel;
        };
    }
    void AdjustPopup(object sender,RoutedEventArgs e)
    {
        if(sender is not MenuItem item || item.Template.FindName("PART_Popup",item) is not Popup popup)return;
        popup.HorizontalOffset=Math.Clamp(l.Menu.Gap,-10,24);
        popup.PopupAnimation=l.Menu.Fade?PopupAnimation.Fade:PopupAnimation.None;
        if(popup.Child is Grid grid)
        {
            grid.MinWidth=Math.Clamp(l.Menu.Width,150,900);
            grid.MaxHeight=Math.Clamp(l.Menu.Height,180,1800);
        }
    }
    static void RunMany(IEnumerable<FolderLink> links)
    {
        var items=links.Where(x=>!x.Divider && !x.Browse && x.Children==null && !Directory.Exists(x.Path)).ToList();
        if(items.Count==0)return;
        if(MessageBox.Show(T("Uruchomić wszystkie pozycje?","Run all items?")+" ("+items.Count+")\n"+
            string.Join("\n",items.Take(10).Select(x=>x.Name)),"MF Launch Bar",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes)
            foreach(var item in items)Safe(()=>Launch(item));
    }
    internal static IEnumerable<List<FolderLink>> Lists(Settings bar)
    {
        yield return bar.Pins;
        foreach(var group in bar.Groups)
            foreach(var pair in Branches(group.Name,group.Folders))yield return pair.links;
    }
    internal static IEnumerable<(string name,List<FolderLink> links)> Branches(string name,List<FolderLink> links)
    {
        yield return (name,links);
        foreach(var child in links.Where(x=>x.Children!=null))
            foreach(var pair in Branches(name+" › "+child.Name,child.Children!))yield return pair;
    }
}
