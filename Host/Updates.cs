using System.Net.Http;
using System.Threading.Tasks;

internal sealed class UpdateOptions
{
    public int Days {get;set;}
    public DateTime Last {get;set;}
    public DateTime After {get;set;}
    public string? Skip {get;set;}
    public string? Latest {get;set;}
}
internal static class Updates
{
    internal const string Releases="https://github.com/mariuszekfeder/MF-Launch-Bar/releases";
    internal static readonly Version Installed=typeof(Program).Assembly.GetName().Version!;
    internal static readonly UpdateOptions Options=Read();
    static string FilePath=>Path.Combine(Program.Home,"Ustawienia","aktualizacje.json");
    static readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromHours(1)};
    static readonly HttpClient client=new(){Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=1024*1024};
    static bool busy;
    static Window? notice;
    static UpdateOptions Read()
    {
        try{if(File.Exists(FilePath))return JsonSerializer.Deserialize<UpdateOptions>(File.ReadAllText(FilePath))??new();}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException){Program.Log(ex);}
        return new();
    }
    static void Save()
    {
        File.WriteAllText(FilePath+".tmp",JsonSerializer.Serialize(Options));
        File.Move(FilePath+".tmp",FilePath,true);
    }
    internal static void Start()
    {
        if(Program.Testing)return;
        timer.Tick+=(_,_)=>Due();
        timer.Start();
        Application.Current.Dispatcher.InvokeAsync(Due,DispatcherPriority.ApplicationIdle);
    }
    static void Due()
    {
        if(Options.Days is not (1 or 7 or 30) || DateTime.UtcNow<Options.After || notice!=null)return;
        if(Options.After!=default || (DateTime.UtcNow-Options.Last).TotalDays>=Options.Days)_=Check(null);
    }
    internal static void Configure(int days)
    {
        Options.Days=days;
        Options.After=default;
        Save();
        Due();
    }
    internal static Version Parse(string json)
    {
        using var doc=JsonDocument.Parse(json);
        var root=doc.RootElement;
        var tag=root.GetProperty("tag_name").GetString();
        if(root.GetProperty("draft").GetBoolean()||root.GetProperty("prerelease").GetBoolean()||
            tag==null || !tag.StartsWith('v') || !Version.TryParse(tag[1..],out var v) || tag!="v"+v)
            throw new InvalidDataException();
        return v;
    }
    internal static string? Package(string json,Version version,string arch){
        if(arch is not ("x86" or "x64"))return null;
        using var doc=JsonDocument.Parse(json);
        if(!doc.RootElement.TryGetProperty("assets",out var files) || files.ValueKind!=JsonValueKind.Array)return null;
        var name=$"MF-Launch-Bar-{version}-Lite-win-{arch}.zip";
        foreach(var asset in files.EnumerateArray())
            if(asset.TryGetProperty("name",out var n) && n.GetString()==name)
                return $"{Releases}/download/v{version}/{name}";
        return null;
    }
    internal static async Task Check(TextBlock? output)
    {
        if(busy){if(output!=null)output.Text=T("Trwa sprawdzanie…","Checking…");return;}
        busy=true;
        if(output!=null)output.Text=T("Sprawdzanie…","Checking…");
        try
        {
            using var request=new HttpRequestMessage(HttpMethod.Get,"https://api.github.com/repos/mariuszekfeder/MF-Launch-Bar/releases/latest");
            request.Headers.UserAgent.ParseAdd("MFLaunchBar/"+Installed.ToString(3));
            using var response=await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            var json=await response.Content.ReadAsStringAsync();
            var latest=Parse(json);
            if(output==null && Options.Days==0)return;
            Options.Latest=latest.ToString();
            Options.Last=DateTime.UtcNow;
            Options.After=default;
            Save();
            bool newer=latest>Installed;
            if(output!=null)output.Text=(newer?T("Dostępna aktualizacja","Update available"):T("Brak nowszego wydania","No newer release"))+" · GitHub v"+latest;
            if(newer && (output!=null || Options.Skip!=latest.ToString()))Show(latest,Package(json,latest,LocalPrograms.ArchitectureName));
        }
        catch(Exception ex)
        {
            if(output!=null)output.Text=T("Nie udało się sprawdzić wersji. Spróbuj później.","Unable to check for updates. Try again later.");
            Program.Log(ex);
        }
        finally{busy=false;}
    }
    static void Show(Version version,string? package)
    {
        if(notice!=null){notice.Activate();return;}
        var body=new StackPanel{Margin=new Thickness(18)};
        var popup=new Window{Title=T("Aktualizacja MF Launch Bar","MF Launch Bar update"),Content=body,
            Width=420,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,ResizeMode=ResizeMode.NoResize};
        body.Children.Add(new TextBlock{Text=T("Dostępna wersja ","Available version ")+version+T("   ·   Zainstalowana ","   ·   Installed ")+Installed.ToString(3),FontSize=16,Margin=new Thickness(0,0,0,12)});
        var buttons=new WrapPanel();
        buttons.Children.Add(Btn(T("Zobacz zmiany","Release notes"),()=>Open(Releases+"/tag/v"+version)));
        if(package!=null)buttons.Children.Add(Btn(T("Pobierz","Download")+" Lite "+LocalPrograms.ArchitectureName,()=>Open(package)));
        else body.Children.Add(new TextBlock{Text=T("Brak pasującej paczki Lite dla ","No matching Lite package for ")+LocalPrograms.ArchitectureName,TextWrapping=TextWrapping.Wrap});
        buttons.Children.Add(Btn(T("Wszystkie pliki na GitHubie","All files on GitHub"),()=>Open(Releases+"/tag/v"+version+"#assets")));
        buttons.Children.Add(Btn(T("Przypomnij jutro","Remind me tomorrow"),()=>{Options.Skip=null;Options.After=DateTime.UtcNow.AddDays(1);Save();popup.Close();}));
        buttons.Children.Add(Btn(T("Pomiń tę wersję","Skip this version"),()=>{Options.Skip=version.ToString();Save();popup.Close();}));
        body.Children.Add(buttons);
        popup.Closed+=(_,_)=>notice=null;
        notice=popup;
        popup.Show();
    }
}
public partial class Editor
{
    int? updateDays;
    void UpdatePage()
    {
        TitleRow(T("Aktualizacje","Updates")+" · MF Launch Bar "+Updates.Installed.ToString(3));
        var opts=Updates.Options;
        int[] days=[0,1,7,30];
        Choose(T("Sprawdzaj na GitHubie","Check GitHub"),[T("Tylko ręcznie","Manual only"),T("Codziennie","Daily"),T("Co tydzień","Weekly"),T("Co 30 dni","Every 30 days")],
            Math.Max(0,Array.IndexOf(days,updateDays??opts.Days)),i=>updateDays=days[i]);
        Hint(T("Sprawdzanie wymaga połączenia z GitHubem. Program tylko powiadamia o nowej wersji. Pobieranie i instalacja są ręczne.",
            "Checking connects to GitHub. You will be notified of new releases. Download and installation are manual."));
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Text=opts.Last==default?"":T("Ostatnio sprawdzono ","Last checked ")+opts.Last.ToLocalTime().ToString("g")+" · GitHub v"+opts.Latest};
        Actions(Btn(T("Sprawdź teraz","Check now"),()=>_ = Updates.Check(status)),Btn(T("Wydania na GitHubie","GitHub releases"),()=>Open(Updates.Releases)));
        Body.Children.Add(status);
    }
}
