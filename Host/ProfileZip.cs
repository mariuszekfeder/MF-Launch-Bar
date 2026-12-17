using System.IO.Compression;

internal static class ProfileZip
{
    const string Links="Skróty/";
    const long Limit=256L*1024*1024;
    static bool Shortcut(string path)=>Path.GetExtension(path).ToLowerInvariant() is ".lnk" or ".url" or ".appref-ms";
    static string SafePath(string root,string relative)
    {
        if(relative.Contains('\\') || relative.Split('/').Any(s=>s.Length==0 || s.EndsWith('.') || s.EndsWith(' ') ||
            s.IndexOfAny(Path.GetInvalidFileNameChars())>=0))
            throw new InvalidDataException(UiText.Get("Nieprawidłowa ścieżka w archiwum."));
        var file=Path.GetFullPath(Path.Combine(root,relative));
        if(!file.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(UiText.Get("Ścieżka poza katalogiem profilu."));
        return file;
    }
    public static (int count,int missing) Save(Profile profile,string destination)
    {
        var copy=Profile.Clone(profile);
        string temp=destination+"."+Guid.NewGuid().ToString("N")+".tmp";
        int count=0,number=0;
        var missing=new List<string>();
        long total=0;
        try
        {
            using(var zip=ZipFile.Open(temp,ZipArchiveMode.Create))
            {
                void Add(string source,string name)
                {
                    total+=new FileInfo(source).Length;
                    if(total>Limit) throw new IOException(UiText.Get("Za dużo danych w archiwum."));
                    zip.CreateEntryFromFile(source,name);
                    if(Shortcut(source)) count++;
                }
                void PackDirectory(string source,string name)
                {
                    zip.CreateEntry(name+"/");
                    foreach(var item in new DirectoryInfo(source).EnumerateFileSystemInfos())
                    {
                        if(item.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                        var target=name+"/"+item.Name;
                        if(item is DirectoryInfo) PackDirectory(item.FullName,target);
                        else if(Shortcut(item.Name) || item.Name.Equals("tlbdata.xml",StringComparison.OrdinalIgnoreCase))
                            Add(item.FullName,target);
                    }
                }
                FolderLink Pack(FolderLink link)
                {
                    if(!Shortcut(link.Path) && !(link.Browse && link.Tlb)) return link;
                    var name=Links+(++number).ToString("D4")+"/"+Path.GetFileName(link.Path);
                    if(Shortcut(link.Path) && File.Exists(link.Path)) Add(link.Path,name);
                    else if(link.Tlb && link.Browse && Directory.Exists(link.Path) &&
                        !File.GetAttributes(link.Path).HasFlag(FileAttributes.ReparsePoint))
                        PackDirectory(link.Path,name);
                    else { missing.Add(link.Path); return link; }
                    return link with { Path=name };
                }
                foreach(var layout in copy.Bars)
                {
                    var b=layout.Bar;
                    Profile.Map(b.Pins,Pack);
                    foreach(var g in b.Groups) Profile.Map(g.Folders,Pack);
                }
                foreach(string folder in new[]{"Skórki","Ikony"})
                    foreach(var file in Directory.EnumerateFiles(Path.Combine(Program.Home,folder)))
                        if(Path.GetExtension(file).ToLowerInvariant() is ".pds" or ".png" or ".zip" or ".ico" or ".jpg" or ".jpeg" or ".bmp")
                            Add(file,folder+"/"+Path.GetFileName(file));
                if(missing.Count>0)
                {
                    using var report=new StreamWriter(zip.CreateEntry("Brakujące skróty.txt").Open());
                    foreach(string line in missing) report.WriteLine(line);
                }
                using var output=zip.CreateEntry("paski.json").Open();
                JsonSerializer.Serialize(output,copy);
            }
            using(var check=ZipFile.OpenRead(temp)) Validate(check);
            File.Move(temp,destination,true);
            return (count,missing.Count);
        }
        finally { if(File.Exists(temp)) File.Delete(temp); }
    }

    static void Validate(ZipArchive zip)
    {
        if(zip.Entries.Count>10000 || zip.Entries.Sum(e=>e.Length)>Limit || zip.GetEntry("paski.json")==null)
            throw new InvalidDataException(UiText.Get("Brak profilu lub przekroczony limit ZIP (256 MB, 10 000 wpisów)."));
    }
    public static Profile Read(string source)
    {
        using var zip=ZipFile.OpenRead(source);
        Validate(zip);
        var root=Path.Combine(Program.Home,"Profile","Import-"+Guid.NewGuid().ToString("N"));
        var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var entry in zip.Entries)
        {
            string name=entry.FullName.TrimEnd('/');
            var path=SafePath(root,name);
            bool valid=name is "paski.json" or "Brakujące skróty.txt" ||
                (name.StartsWith(Links,StringComparison.Ordinal) && (entry.FullName.EndsWith('/') || Shortcut(name) ||
                    entry.Name.Equals("tlbdata.xml",StringComparison.OrdinalIgnoreCase))) ||
                ((name.StartsWith("Ikony/") || name.StartsWith("Skórki/")) &&
                    Path.GetExtension(name).ToLowerInvariant() is ".pds" or ".png" or ".zip" or ".ico" or ".jpg" or ".jpeg" or ".bmp");
            if(!valid || !paths.Add(path)) throw new InvalidDataException(UiText.Get("Nieobsługiwany lub powtórzony wpis w ZIP."));
        }
        FolderLink Resolve(FolderLink link)
        {
            if(!link.Path.StartsWith(Links,StringComparison.Ordinal)) return link;
            string path=SafePath(root,link.Path);
            if(!paths.Contains(path)) throw new InvalidDataException(UiText.Get("W ZIP brakuje skrótu."));
            return link with { Path=path };
        }
        using var reader=new StreamReader(zip.GetEntry("paski.json")!.Open());
        var profile=Profile.Parse(reader.ReadToEnd(),Resolve);
        Directory.CreateDirectory(root);
        foreach(var entry in zip.Entries)
        {
            var path=SafePath(root,entry.FullName.TrimEnd('/'));
            if(entry.FullName.EndsWith('/')) Directory.CreateDirectory(path);
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                entry.ExtractToFile(path);
            }
        }
        // Keep the unpacked profile usable independently of the archive.
        profile.Save(Path.Combine(root,"paski.json"));
        return profile;
    }
}
