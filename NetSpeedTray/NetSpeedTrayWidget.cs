using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

public sealed class NetSpeedTrayWidget : IWidget
{
    public string Name => UiText.Get("NetSpeedTray · oryginalny panel");
    public Field[] Fields => [new("cuts",UiText.Get("Podział panelu bocznego (%)"),"29,59,80")];
    public int Seconds => 1;
    readonly Grid view = new() { VerticalAlignment = VerticalAlignment.Center, Background = Brushes.Transparent };
    readonly TextBlock status = new() { Text = "NetSpeedTray", Margin = new Thickness(8,0,8,0), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    static NetSpeedTrayWidget? owner;
    // A replacement widget may attach before the Qt thread processes the async restore.
    static (nint Handle,int Pid,int X,int Y,long Time)? returning;
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern nint FindWindow(string className,string? title);
    void RememberOrigin(nint handle)
    {
        if(preview)return;
        // A newly created widget can see the previous toolbar's coordinates until Qt processes the move.
        if(returning is {} last && last.Handle==handle && last.Pid==pid &&
            Environment.TickCount64-last.Time<3000)
        {
            original[0]=last.X;
            original[1]=last.Y;
            return;
        }
        // Recover a stale toolbar position only if NST has a saved location on the Windows taskbar.
        try
        {
            var file=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "NetSpeedTray","NetSpeedTray_Config.json");
            if(!System.IO.File.Exists(file))return;
            using var json=System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllBytes(file));
            var cfg=json.RootElement;
            if(!cfg.TryGetProperty("free_move",out var free) || free.ValueKind!=System.Text.Json.JsonValueKind.True ||
                !cfg.TryGetProperty("position_x",out var px) || !px.TryGetInt32(out int x) ||
                !cfg.TryGetProperty("position_y",out var py) || !py.TryGetInt32(out int y))return;
            int w=original[2]-original[0],h=original[3]-original[1];
            bool OnTaskbar(int left,int top)
            {
                var center=new System.Drawing.Point(left+w/2,top+h/2);
                var tray=new int[4];
                return GetWindowRect(FindWindow("Shell_TrayWnd",null),tray) &&
                    System.Drawing.Rectangle.FromLTRB(tray[0],tray[1],tray[2],tray[3]).Contains(center) &&
                    left>=tray[0]-10 && top>=tray[1]-10 && (long)left+w<=tray[2]+10 && (long)top+h<=tray[3]+10;
            }
            if(!OnTaskbar(original[0],original[1]) && OnTaskbar(x,y))
            {
                original[0]=x;
                original[1]=y;
            }
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException) {}
    }
    nint window;
    int pid;
    int[] original = new int[4];
    bool stopped, preview, moved, raise, repaint;
    long clippedSince, nextMove;
    long nextScan;
    Window? bar;
    int side=-1;
    bool expanded;
    Button? toggle;

    public FrameworkElement Create(Context c)
    {
        preview = c.Preview;
        if(c.Launcher?.Direction==Orientation.Vertical)
        {
            side=c.Options.Num("sideMode",0);
            if(side==2){view.Visibility=Visibility.Collapsed;return view;}
            expanded=side==1;
            sideWidth=Math.Clamp(c.Options.Num("width",172),120,420)-32;
            var cuts=c.Options.Get("cuts","29,59,80").Split(',');
            var values=new System.Collections.Generic.SortedSet<int>{0,100};
            foreach(var value in cuts) if(int.TryParse(value,out int v) && v>0 && v<100 && values.Count<9) values.Add(v);
            splits=new int[values.Count];values.CopyTo(splits);
            toggle=c.Button("NST",()=>{ expanded=!expanded; Tick(); });
            toggle.Margin=new Thickness(16,0,0,0);
            view.Children.Add(toggle);
            status.Visibility=Visibility.Collapsed;
        }
        else view.Children.Add(status);
        var grip = new TextBlock { Text="⠿", Width=16, HorizontalAlignment=HorizontalAlignment.Left,
            VerticalAlignment=VerticalAlignment.Center, Opacity=.65, ToolTip=UiText.Get("Przeciągnij, aby przesunąć NetSpeedTray") };
        view.Children.Add(grip);
        if (!preview && owner != null)
        {
            view.Visibility = Visibility.Collapsed;
            return view;
        }
        if (!preview) owner=this;
        timer.Tick += (_,_) => Tick();
        view.Loaded += (_,_) =>
        {
            if (preview || stopped || owner != this || bar != null) return;
            bar=Window.GetWindow(view);
            if (bar == null) return;
            bar.LocationChanged += Changed;
            bar.Activated += Changed;
            bar.Closed += Closed;
            timer.Start();
            Tick();
        };
        Tick();
        return view;
    }
    void Changed(object? sender,EventArgs e) { raise=true; }
    void Closed(object? sender,EventArgs e) => Stop();

    delegate bool Callback(nint window, nint state);
    [DllImport("user32.dll")] static extern bool EnumWindows(Callback callback, nint state);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out int processId);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] static extern bool IsIconic(nint window);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(nint window, StringBuilder name, int count);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(nint window, StringBuilder text, int count);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint window, [Out] int[] rect);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint h,nint order,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern bool RedrawWindow(nint h,nint rect,nint region,uint flags);
    const uint KeepSize=1, KeepOrder=4, NoActivate=16, AsyncPosition=0x4000;

    // The host can move above the Qt panel without changing either rectangle.
    [DllImport("user32.dll")] static extern nint GetWindow(nint hwnd,uint command);
    static bool CoveredByBar(nint panel,nint host)
    {
        const uint previous=3;
        for(int i=0;i<128 && panel!=0;i++)
        {
            panel=GetWindow(panel,previous);
            if(panel==host)return true;
        }
        return false;
    }

    static bool IsPanel(nint h,int id)
    {
        if (h==0 || GetWindowThreadProcessId(h,out int process)==0 || process!=id) return false;
        var name=new StringBuilder(160);
        GetClassName(h,name,name.Capacity);
        if (!name.ToString().StartsWith("Qt",StringComparison.Ordinal) || !name.ToString().Contains("QWindowTool",StringComparison.Ordinal)) return false;
        GetWindowText(h,name,name.Capacity);
        return name.ToString()=="NetSpeedTray";
    }
    void Find()
    {
        Release(); failed=false; window=0;
        moved=repaint=false; clippedSince=nextMove=0;
        if (Environment.TickCount64 < nextScan) return;
        nextScan=Environment.TickCount64+1500;
        foreach (var proc in Process.GetProcessesByName("NetSpeedTray"))
        {
            using(proc)
            {
                if (window!=0) continue;
                pid=proc.Id;
                EnumWindows((h,_)=>{
                    if (!IsPanel(h,pid) || !IsWindowVisible(h) || IsIconic(h) || !GetWindowRect(h,original)) return true;
                    RememberOrigin(h);
                    window=h;
                    return false;
                },0);
            }
        }
    }

    public void Tick()
    {
        if(stopped) return;
        if(!IsPanel(window,pid)) Find();
        var r=new int[4];
        if(window==0 || !GetWindowRect(window,r) || !IsWindowVisible(window) || IsIconic(window))
        {
            Release(); if(toggle!=null){toggle.Content="NST · offline";toggle.ToolTip=UiText.Get("Uruchom NetSpeedTray");return;}
            status.Text=UiText.Get("NST · uruchom NetSpeedTray");
            status.Visibility=Visibility.Visible;
            view.Width=view.Height=double.NaN;
            return;
        }
        var scale=VisualTreeHelper.GetDpi(view);
        int w=r[2]-r[0], h=r[3]-r[1];
        if(w<=0 || h<=0) return;
        if(toggle!=null && side==0 && !expanded && !failed)
        {
            if(preview)
            {
                toggle.Margin=default;
                toggle.Width=sideWidth;
                toggle.Height=RowHeight(w,h,scale.DpiScaleY,out _)*(splits.Length-1)/scale.DpiScaleY;
                toggle.Content="NetSpeedTray";
                return;
            }
            if(bar==null || !view.IsLoaded || !view.IsArrangeValid)return;
            var rect=new int[4];
            if(GetWindowRect(new WindowInteropHelper(bar).Handle,rect) && StackPanelImage(w,h,rect,r,scale.DpiScaleY))return;
        }
        if(toggle!=null)
        {
            Release();
            toggle.Height=double.NaN;
            toggle.Width=double.NaN;
            toggle.Content=expanded ? "NST  −" : "NST  +";
            toggle.ToolTip=expanded && side==0 ? UiText.Get("Zwiń do kolumny") : expanded ? UiText.Get("Przywróć panel na pasek zadań") : UiText.Get("Pokaż wykresy obok paska");
            if(!expanded){Restore();return;}
        }
        else
        {
            view.Width=16+w/scale.DpiScaleX;
            view.Height=h/scale.DpiScaleY;
        }
        if(preview || bar==null || owner!=this || !view.IsLoaded || !view.IsArrangeValid) return;
        var pos=view.PointToScreen(new Point(16,0));
        int x=(int)Math.Round(pos.X), y=(int)Math.Round(pos.Y);
        var bounds=new int[4];
        if(!GetWindowRect(new WindowInteropHelper(bar).Handle,bounds)) return;
        bool clipped=x<bounds[0]-1 || y<bounds[1]-1 || x+w>bounds[2]+1 || y+h>bounds[3]+1;
        if(side>=0)
        {
            var screen=System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(bar).Handle).Bounds;
            bool left=bounds[0]-screen.Left<screen.Right-bounds[2];
            x=Math.Clamp(left?bounds[2]:bounds[0]-w,screen.Left,Math.Max(screen.Left,screen.Right-w));
            y=Math.Clamp(y,screen.Top,Math.Max(screen.Top,screen.Bottom-h));
            clipped=bounds[2]-bounds[0]<32;
        }
        if(clipped)
        {
            // Let WPF finish layout. Do not hide a Qt window from outside its event loop.
            if(clippedSince==0) clippedSince=Environment.TickCount64;
            if(moved && Environment.TickCount64-clippedSince>=600) Restore();
            return;
        }
        clippedSince=0;
        if(!moved || r[0]!=x || r[1]!=y || raise || CoveredByBar(window,new WindowInteropHelper(bar).Handle))
        {
            if(Environment.TickCount64<nextMove) return;
            nextMove=Environment.TickCount64+180;
            if(!SetWindowPos(window,0,x,y,0,0,KeepSize|NoActivate|AsyncPosition))
            {
                status.Text=UiText.Get("NST · brak dostępu do okna");
                status.Visibility=Visibility.Visible;
                return;
            }
            moved=true;
            raise=false;
            repaint=true;
        }
        else if(repaint)
        {
            RedrawWindow(window,0,0,1);
            repaint=false;
        }
        status.Visibility=Visibility.Collapsed;
    }

    // Vertical view: live DWM slices of the one Qt panel, in physical pixels.
    [StructLayout(LayoutKind.Sequential)] struct Area { public int left,top,right,bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Properties
    {
        public uint flags;
        public Area dest,source;
        public byte opacity;
        public int visible,client;
    }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(nint dest,nint src,out nint thumb);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(nint thumb);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(nint thumb,ref Properties p);
    readonly System.Collections.Generic.List<nint> thumbs=new();
    int[] splits=[0,28,56,78,100];
    double sideWidth=156;
    bool failed;
    void Release()
    {
        foreach(var thumb in thumbs) DwmUnregisterThumbnail(thumb);
        thumbs.Clear();
    }
    int RowHeight(int w,int h,double scale,out double factor)
    {
        int n=splits.Length-1;
        factor=1;
        for(int i=0;i<n;i++) factor=Math.Min(factor,sideWidth*scale*100/((splits[i+1]-splits[i])*w));
        return Math.Max(1,(int)Math.Round(factor*h));
    }
    bool StackPanelImage(int w,int h,int[] bounds,int[] r,double scale)
    {
        if(bar==null || toggle==null || failed) return false;
        int n=splits.Length-1;
        int height=RowHeight(w,h,scale,out double factor);
        toggle.Width=sideWidth;
        toggle.Height=height*n/scale;
        toggle.Margin=default;
        toggle.Content="";
        toggle.ToolTip=UiText.Get("Kliknij, aby otworzyć oryginalny panel NST");
        if(!view.IsArrangeValid || view.ActualHeight<toggle.Height-1) return true;
        var origin=toggle.PointToScreen(new Point());
        int top=(int)Math.Round(origin.Y)-bounds[1];
        if(top<0 || top+n*height>bounds[3]-bounds[1]+1 || bounds[2]-bounds[0]<32)
        {
            Release();
            return true;
        }
        for(int i=0;i<n;i++)
        {
            if(thumbs.Count<=i)
            {
                if(DwmRegisterThumbnail(new WindowInteropHelper(bar).Handle,window,out var image)!=0){Release();failed=true;return false;}
                thumbs.Add(image);
            }
            int a=w*splits[i]/100, b=w*splits[i+1]/100;
            int width=(int)Math.Round((b-a)*factor);
            int x=(int)Math.Round(origin.X+sideWidth*scale/2)-bounds[0]-width/2;
            var properties=new Properties { flags=15, visible=1,opacity=255,
                source=new Area{left=a,right=b,bottom=h},
                dest=new Area{left=x,right=x+width,top=top+i*height,bottom=top+(i+1)*height} };
            if(DwmUpdateThumbnailProperties(thumbs[i],ref properties)!=0){Release();failed=true;return false;}
        }
        var desktop=System.Windows.Forms.SystemInformation.VirtualScreen;
        if(!moved || r[0]!=desktop.Left-w-8)
        {
            if(!SetWindowPos(window,0,desktop.Left-w-8,original[1],0,0,KeepSize|KeepOrder|NoActivate|AsyncPosition))
            { Release();failed=true;return false; }
            moved=true;
        }
        return true;
    }
    void Restore()
    {
        if(!moved || !IsPanel(window,pid)) return;
        if(SetWindowPos(window,0,original[0],original[1],0,0,KeepSize|KeepOrder|NoActivate|AsyncPosition))
        {
            RedrawWindow(window,0,0,1);
            returning=(window,pid,original[0],original[1],Environment.TickCount64);
            moved=repaint=false;
        }
    }

    public void Stop()
    {
        if(stopped)return;
        stopped=true;
        timer.Stop();
        if(bar!=null){bar.LocationChanged-=Changed;bar.Activated-=Changed;bar.Closed-=Closed;}
        Release();
        if(owner!=this)return;
        owner=null;
        Restore();
    }
}
