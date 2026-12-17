using System.Windows.Controls.Primitives;
sealed partial class Strip
{
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint h,out int pid);
    readonly DispatcherTimer watch=new(){Interval=TimeSpan.FromMilliseconds(850)};
    readonly Dictionary<string,string> conditions=[];
    readonly Dictionary<string,bool> backgroundApps=new(StringComparer.OrdinalIgnoreCase);
    string activeApp="";
    internal static bool Matches(string? rules,string name,Func<string,bool> running)
    {
        if(string.IsNullOrWhiteSpace(rules))return true;
        foreach(string rule in rules.Split([',',';'],StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries))
        {
            string key=rule.TrimStart('+').Trim();
            if(key.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))key=key[..^4];
            if(key.Length>0 && (rule.StartsWith('+') ? running(key) : key.Equals(name,StringComparison.OrdinalIgnoreCase))) return true;
        }
        return false;
    }
    bool Running(string key)
    {
        if(backgroundApps.TryGetValue(key,out bool value))return value;
        var found=Process.GetProcessesByName(key);
        foreach(var p in found)p.Dispose();
        return backgroundApps[key]=found.Length!=0;
    }
    void Watch()
    {
        if(preview || Busy || Mouse.Captured!=null)return;
        GetWindowThreadProcessId(GetForegroundWindow(),out var pid);
        if(pid!=Environment.ProcessId)
        {
            try{using var p=Process.GetProcessById(pid);activeApp=p.ProcessName;}
            catch(Exception e) when(e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){activeApp="";}
        }
        backgroundApps.Clear();
        foreach(var cell in Cells())
            cell.Visibility=Matches(conditions.GetValueOrDefault((string)cell.Tag),activeApp,Running)?Visibility.Visible:Visibility.Collapsed;
    }
    void ConfigureRules()
    {
        conditions.Clear();
        foreach(var g in b.Groups) if(!string.IsNullOrWhiteSpace(g.Apps))conditions["Grupy:"+g.BarId]=g.Apps;
        foreach(var p in b.Pins) if(!string.IsNullOrWhiteSpace(p.Apps))conditions["Skróty:"+p.BarId]=p.Apps;
        if(!preview)
        {
            if(conditions.Count==0)
            {
                watch.Stop();
                foreach(var cell in Cells()) cell.Visibility=Visibility.Visible;
            }
            else{Watch();watch.Start();}
        }
    }
}

static class Blur
{
    [StructLayout(LayoutKind.Sequential)] struct Policy {public int State,Flags; public uint Tint; public int Anim;}
    [StructLayout(LayoutKind.Sequential)] struct Data {public int Attribute; public nint Pointer;public nuint Size;}
    [DllImport("user32.dll")] static extern bool SetWindowCompositionAttribute(nint hwnd,ref Data data);
    internal static void Apply(nint hwnd,bool enabled)
    {
        if(Program.Testing || hwnd==0)return;
        int n=Marshal.SizeOf<Policy>();
        var memory=Marshal.AllocHGlobal(n);
        try
        {
            Marshal.StructureToPtr(new Policy{State=enabled?4:0,Tint=0x451B1610},memory,false);
            var data=new Data{Attribute=19,Pointer=memory,Size=(nuint)n};
            if(!SetWindowCompositionAttribute(hwnd,ref data) && enabled) Program.Notify(UiText.Get("Rozmycie Acrylic jest niedostępne."));
        }
        catch(EntryPointNotFoundException){Program.Notify(UiText.Get("Ten system nie obsługuje efektu Acrylic."));}
        finally{Marshal.FreeHGlobal(memory);}
    }
}
