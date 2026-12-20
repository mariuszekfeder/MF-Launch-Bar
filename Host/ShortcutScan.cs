using System.Threading;

internal enum Health { Available, Broken, Offline, Duplicate, Link }
internal record ScanEntry(string Section,List<FolderLink> Parent,FolderLink Item,Action? Persist,
    bool ReadOnly,string Target,Health State,bool Stored)
{
    internal void Change(FolderLink? replacement)
    {
        if(ReadOnly) throw new InvalidOperationException();
        int i=Parent.FindIndex(x=>ReferenceEquals(x,Item));
        if(i<0)throw new IOException(T("Sprawdź skróty ponownie.","Rescan shortcuts."));
        if(replacement==null)Parent.RemoveAt(i);else Parent[i]=replacement;
        Persist?.Invoke();
    }
}

internal sealed class ShortcutScan
{
    internal readonly List<ScanEntry> Entries=[];
    internal readonly List<string> Warnings=[];
    readonly HashSet<string> seen=new(StringComparer.OrdinalIgnoreCase);
    int remaining=5000;
    internal static ShortcutScan Run(Settings bar,bool nested,CancellationToken cancel=default)
    {
        var scan=new ShortcutScan();
        scan.Visit(Get("Przypięte skróty"),bar.Pins,null,false,nested,0,cancel);
        foreach(var group in bar.Groups)
            scan.Visit(group.Name,group.Folders,null,false,nested,0,cancel);
        if(scan.remaining<0)scan.Warnings.Add(T("Osiągnięto limit 5000 pozycji. Wynik częściowy.","5000 item limit reached. Partial results."));
        return scan;
    }
    void Visit(string section,List<FolderLink> list,Action? save,bool readOnly,bool nested,int depth,CancellationToken cancel)
    {
        if(depth>20){Warnings.Add(section);return;}
        foreach(var item in list)
        {
            cancel.ThrowIfCancellationRequested();
            if(--remaining<0)return;
            if(item.Divider)continue;
            string name=section+" › "+item.Name;
            if(item.Children!=null)
            {
                if(nested)Visit(name,item.Children,save,readOnly,nested,depth+1,cancel);
                continue;
            }
            if(item.Browse && !Strip.SystemFolders.ContainsKey(item.Path))
            {
                if(!nested)continue;
                try
                {
                    if(item.Tlb)
                    {
                        var branch=TlbImport.Read(item.Path);
                        Visit(name,branch,TlbImport.Localize(list,item,branch,save),readOnly,true,depth+1,cancel);
                    }
                    else
                    {
                        // Ordinary Explorer folders are live views. Never rewrite their contents.
                        if((File.GetAttributes(item.Path)&FileAttributes.ReparsePoint)!=0){Warnings.Add(name);continue;}
                        var branch=new List<FolderLink>();
                        int visited=0;
                        foreach(var f in new DirectoryInfo(item.Path).EnumerateFileSystemInfos())
                        {
                            cancel.ThrowIfCancellationRequested();
                            if(++visited>5000){Warnings.Add(name);break;}
                            if(f is DirectoryInfo || f.Extension.ToLowerInvariant() is ".lnk" or ".url" or ".appref-ms")
                                branch.Add(new FolderLink(f.Name,f.FullName,f is DirectoryInfo));
                        }
                        Visit(name,branch,null,true,true,depth+1,cancel);
                    }
                }
                catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException)
                {Warnings.Add(name+" · "+e.Message);}
                continue;
            }
            var target=Strip.TargetPath(item.Path,out var args);
            bool special=Strip.Web(target)||Strip.SystemFolders.ContainsKey(target);
            bool exists=special||File.Exists(target)||Directory.Exists(target);
            var key=target+"\n"+(string.IsNullOrWhiteSpace(item.Arguments)?args:item.Arguments)+"\n"+item.WorkingFolder+"\n"+item.Elevated;
            Health health=!exists ? (Directory.Exists(Path.GetPathRoot(target))?Health.Broken:Health.Offline)
                : !seen.Add(key)?Health.Duplicate:special?Health.Link:Health.Available;
            bool stored=item.Path.StartsWith(Path.Combine(Program.Home,"Ustawienia","Skróty")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
            Entries.Add(new(section,list,item,save,readOnly,target,health,stored));
        }
    }

    internal static string? Suggest(ScanEntry entry)
    {
        string filename=Path.GetFileName(entry.Target);
        if(filename.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
        {
            var found=LocalPrograms.Find(Path.GetFileNameWithoutExtension(filename)).file;
            if(File.Exists(found))return found;
        }
        var roots=new[]{Environment.SpecialFolder.Programs,Environment.SpecialFolder.CommonPrograms};
        foreach(var path in LocalPrograms.Discover(roots.Select(x=>Environment.GetFolderPath(x))))
        {
            var candidate=Strip.TargetPath(path,out _);
            if(!File.Exists(candidate))continue;
            if(Path.GetFileName(candidate).Equals(filename,StringComparison.OrdinalIgnoreCase)
                || Path.GetFileNameWithoutExtension(path).Equals(entry.Item.Name,StringComparison.OrdinalIgnoreCase))
                return path;
        }
        return null;
    }
}
