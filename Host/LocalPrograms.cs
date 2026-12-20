using Microsoft.Win32;

internal static class LocalPrograms
{
    internal static string ArchitectureName=>RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant();
    internal static string SystemInfo {
        get {
            var os=Environment.OSVersion.Version;
            var name=os.Major==10 ? (os.Build>=22000?"Windows 11":"Windows 10") : RuntimeInformation.OSDescription;
            return $"{name} ({os.Build}) · {RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}  /  MF Launch Bar · {ArchitectureName}";
        }
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool QueryFullProcessImageName(Microsoft.Win32.SafeHandles.SafeProcessHandle process,uint flags,System.Text.StringBuilder path,ref int length);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern Microsoft.Win32.SafeHandles.SafeProcessHandle OpenProcess(uint rights,bool inherit,int id);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern uint QueryDosDevice(string drive,System.Text.StringBuilder target,int length);
    internal static string? ImagePath(int pid){
        using var handle=OpenProcess(0x1000,false,pid);
        if(handle.IsInvalid)return null;
        int length=32767;
        var path=new System.Text.StringBuilder(length);
        if(!QueryFullProcessImageName(handle,0,path,ref length))return null;
        var image=path.ToString();
        if(image.StartsWith(@"\Device\",StringComparison.OrdinalIgnoreCase)){
            var target=new System.Text.StringBuilder(32767);
            foreach(var drive in Environment.GetLogicalDrives()){
                if(QueryDosDevice(drive[..2],target,target.Capacity)==0)continue;
                var prefix=target.ToString()+@"\";
                if(image.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return drive+image[prefix.Length..];
            }
        }
        return image;
    }
    internal const string DotNet = "https://dotnet.microsoft.com/en-us/download/dotnet/10.0";
    internal const string Nst = "https://github.com/erez-c137/NetSpeedTray/releases/latest";
    internal const string Aimp = "https://aimp.ru/?do=download&os=windows";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Entry = "PasekDyskow2";
    static string Command => "\"" + Path.Combine(AppContext.BaseDirectory,"MF Launch Bar.exe") + "\"";
    internal static string? StartupCommand()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(Entry) as string;
    }
    internal static bool Startup => string.Equals(StartupCommand(),Command,StringComparison.OrdinalIgnoreCase);
    internal static void SetStartup(bool enabled)
    {
        if (Program.Testing) throw new InvalidOperationException(UiText.Get("Autostart jest niedostępny podczas testów."));
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
        {
            if (Command.Length>260) throw new IOException(UiText.Get("Ścieżka do programu jest za długa dla autostartu Windows."));
            key.SetValue(Entry,Command);
        }
        else if (Startup) key.DeleteValue(Entry,false);
    }

    internal static (string? file,bool running) Find(string name)
    {
        string? path=null;
        bool running=false;
        foreach(var process in Process.GetProcessesByName(name))
        {
            using(process)
            {
                running=true;
                try { path ??= ImagePath(process.Id); }
                catch(Exception ex) when(ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
            }
        }
        if(path!=null) return (path,running);
        string file=name+".exe";
        foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})
        foreach(var view in Environment.Is64BitOperatingSystem ? new[]{RegistryView.Registry64,RegistryView.Registry32} : new[]{RegistryView.Registry32})
        {
            try
            {
                using var baseKey=RegistryKey.OpenBaseKey(hive,view);
                using var key=baseKey.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\"+file);
                var candidate=(key?.GetValue("") as string)?.Trim('"');
                if(File.Exists(candidate)) return (candidate,running);
            }
            catch(Exception e) when(e is UnauthorizedAccessException or System.Security.SecurityException) { }
        }
        string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        foreach(var root in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetEnvironmentVariable("ProgramW6432"),Path.Combine(local,"Programs"),local,Program.Home}.OfType<string>().Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var candidate=Path.Combine(root,name,file);
            if(File.Exists(candidate)) return (candidate,running);
        }
        return (null,running);
    }
    internal static string[] Discover(IEnumerable<string> roots)
    {
        var items=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var options=new EnumerationOptions { RecurseSubdirectories=true, IgnoreInaccessible=true,
            AttributesToSkip=FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System };
        foreach(string root in roots)
        {
            if(!Directory.Exists(root)) continue;
            try { foreach(var f in Directory.EnumerateFiles(root,"*.lnk",options)) items.Add(f); }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { }
        }
        return items.OrderBy(x=>Path.GetFileNameWithoutExtension(x),StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}

public partial class Editor
{
    bool? startupChange;
    bool SaveEditor()
    {
        if(startupChange==true && !LocalPrograms.Startup && LocalPrograms.StartupCommand()!=null &&
            !Confirm(UiText.Get("Inna kopia paska ma już ustawiony autostart. Zastąpić ją bieżącą kopią?"))) return false;
        Program.Commit(Profile.Clone(draft));
        if(updateDays is int days){Updates.Configure(days);updateDays=null;}
        if(newPassword!=null){Access.Set(newPassword);newPassword=null;}
        if(startupChange is bool enabled)
        {
            LocalPrograms.SetStartup(enabled);
            startupChange=null;
        }
        Status.Text=UiText.Get("Zapisano zmiany"); return true;
    }
    void Integrations()
    {
        TitleRow(UiText.Get("Uruchamianie"));
        Toggle(UiText.Get("Uruchamiaj pasek po zalogowaniu do Windows"),startupChange ?? LocalPrograms.Startup,
            enabled=>startupChange=enabled);
        Hint(UiText.Get("Dotyczy bieżącego użytkownika i tej lokalizacji paska. Po przeniesieniu programu włącz opcję ponownie."));
        TitleRow(UiText.Get("Wykryte programy"));
        Hint(LocalPrograms.SystemInfo);
        Hint(".NET Desktop Runtime "+LocalPrograms.ArchitectureName+"   ·   "+Environment.Version+UiText.Get("   ·   działa"));
        Actions(Btn(T("Pobierz","Download")+" .NET Desktop Runtime 10.0 "+LocalPrograms.ArchitectureName+" ↗",()=>Open(LocalPrograms.DotNet)));
        void Display(string name,string url,string feature)
        {
            var (path,running)=LocalPrograms.Find(name);
            var state=running ? UiText.Get("działa") : path!=null ? "wykryto" : UiText.Get("nie wykryto");
            Hint($"{name}   ·   {state}   ·   {feature}"+(path!=null ? "\n"+path : ""));
            var get=Btn(UiText.Get("Pobierz ")+name+" ↗",()=>Open(url));
            if(!running && path!=null) Actions(Btn(UiText.Get("Uruchom ")+name,()=>Open(path)),get);
            else Actions(get);
        }
        Display("NetSpeedTray",LocalPrograms.Nst,UiText.Get("wykresy na pasku"));
        Display("AIMP",LocalPrograms.Aimp,UiText.Get("tytuł nagrania w odtwarzaczu"));
        Actions(Btn(UiText.Get("Sprawdź ponownie"),()=>Page(true)));
    }

    string? SelectProgram(string initial="")
    {
        var files=LocalPrograms.Discover(new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)});
        var dialog=new Window { Owner=this,Title=UiText.Get("Programy z menu Start"),Width=600,Height=460,
            WindowStartupLocation=WindowStartupLocation.CenterOwner };
        var body=new DockPanel { Margin=new Thickness(16) };
        dialog.Content=body;
        var search=new TextBox { Text=initial, Padding=new Thickness(6), Margin=new Thickness(0,0,0,8) };
        var list=new ListBox { DisplayMemberPath="Name",SelectedValuePath="Path" };
        var path=new TextBlock { TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8) };
        var actions=new StackPanel { Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right };
        var choose=Btn(UiText.Get("Wybierz"),()=>{ if(list.SelectedValue is string) dialog.DialogResult=true; });
        choose.IsDefault=true;
        var cancel=Btn(UiText.Get("Anuluj"),()=>dialog.DialogResult=false); cancel.IsCancel=true;
        actions.Children.Add(choose);actions.Children.Add(cancel);
        DockPanel.SetDock(search,Dock.Top);DockPanel.SetDock(actions,Dock.Bottom);DockPanel.SetDock(path,Dock.Bottom);
        body.Children.Add(search);body.Children.Add(actions);body.Children.Add(path);body.Children.Add(list);
        void Filter()
        {
            list.ItemsSource=files.Select(f=>new { Name=Path.GetFileNameWithoutExtension(f),Path=f })
                .Where(x=>x.Name.Contains(search.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)).ToArray();
            list.SelectedIndex=list.Items.Count>0 ? 0 : -1;
            choose.IsEnabled=list.Items.Count>0;
            if(!choose.IsEnabled) path.Text=UiText.Get("Brak wyników. Zmień wyszukiwaną nazwę lub wybierz plik ręcznie.");
        }
        list.SelectionChanged+=(_,_)=>path.Text=list.SelectedValue as string ?? "";
        search.TextChanged+=(_,_)=>Filter();
        dialog.Loaded+=(_,_)=>{search.Focus();search.SelectAll();};
        Filter();
        return dialog.ShowDialog()==true ? list.SelectedValue as string : null;
    }
}

