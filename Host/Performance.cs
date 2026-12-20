static class WidgetStats
{
    static readonly Dictionary<string,(long N,double Ms,long Bytes)> samples=[];
    internal static void Record(string id,long start,long before){
        long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        var old=samples.GetValueOrDefault(id);
        samples[id]=(old.N+1,old.Ms+Stopwatch.GetElapsedTime(start).TotalMilliseconds,old.Bytes+allocated);
    }
    internal static void Show(){
        var text=new TextBlock{FontFamily=new FontFamily("Consolas"),Margin=new Thickness(18)};
        var popup=new Window{Title=T("Diagnostyka wtyczek","Widget diagnostics"),Width=565,Height=440,Content=new ScrollViewer{Content=text},WindowStartupLocation=WindowStartupLocation.CenterScreen};
        void Refresh(){
            using var p=Process.GetCurrentProcess();
            text.Text=T("Pamięć procesu","Process working set")+$"   {p.WorkingSet64/1048576d:N1} MiB\n\n"+
                T("Średnio na wywołanie Tick przez pasek","Per toolbar Tick call, average")+"\n"+
                T("Pamięć przydzielona na wątku interfejsu","Allocations on the UI thread")+"\n\n"+
                T("Wtyczka           Wywołania       ms         KiB","Widget                Calls       ms         KiB")+"\n"+
                string.Join("\n",samples.OrderByDescending(x=>x.Value.Ms/x.Value.N).Select(x=>$"{x.Key,-18}{x.Value.N,9}{x.Value.Ms/x.Value.N,9:F3}{x.Value.Bytes/1024d/x.Value.N,12:F2}"));
        }
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=(_,_)=>Refresh();popup.Closed+=(_,_)=>timer.Stop();Refresh();timer.Start();popup.ShowDialog();
    }
}