static class MyIcons
{
    internal static string Root => Path.Combine(Program.Home,"Ikony");
    internal static string Folder => Path.Combine(Root,"Moje ikony");
    static bool Supported(string path)=>Path.GetExtension(path).ToLowerInvariant() is ".png" or ".ico" or ".bmp" or ".jpg" or ".jpeg";
    internal static IEnumerable<string> Files(string dir)=>Directory.EnumerateFiles(dir,"*",new EnumerationOptions{
        IgnoreInaccessible=true,AttributesToSkip=FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System
    }).Where(Supported).OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase);

    internal static string Id(byte[] data){
        var image=new FormatConvertedBitmap(Decode(data),PixelFormats.Bgra32,null,0);
        int width=image.PixelWidth,height=image.PixelHeight;
        if((long)width*height>16000000)throw new InvalidDataException(Get("Za duża ikona."));
        var bytes=new byte[width*height*4];
        image.CopyPixels(bytes,width*4,0);
        return $"{width}x{height}:"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    }

    static string SafeName(string name){
        var clean=new string(name.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c).Take(100).ToArray()).Trim().TrimEnd('.');
        if(clean.Length==0)clean="Icon";
        if(System.Text.RegularExpressions.Regex.IsMatch(clean,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",System.Text.RegularExpressions.RegexOptions.IgnoreCase))clean="_"+clean;
        return clean;
    }
    static Dictionary<string,string> Index(){
        Directory.CreateDirectory(Folder);
        var index=new Dictionary<string,string>();
        foreach(var path in Files(Folder)){
            try{index.TryAdd(Id(ImportIcon(path)),path);}
            catch(Exception e)when(e is IOException or UnauthorizedAccessException or FormatException or NotSupportedException or ArgumentException or COMException){}
        }
        return index;
    }
    internal static string Store(string name,byte[] bytes,Dictionary<string,string>? index=null){
        index??=Index();
        string id=Id(bytes);
        if(index.TryGetValue(id,out var match))return match;
        string stem=SafeName(Supported(name)?Path.GetFileNameWithoutExtension(name):name);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(Decode(bytes)));
        string tmp=Path.Combine(Folder,Guid.NewGuid()+".tmp");
        try{
            using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))png.Save(output);
            for(int i=1;;i++){
                var path=Path.Combine(Folder,stem+(i==1?"":$" ({i})")+".png");
                if(File.Exists(path)||Directory.Exists(path))continue;
                File.Move(tmp,path);
                return index[id]=path;
            }
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }

    internal static void Migrate(Profile profile){
        string marker=Path.Combine(Program.Home,"Ustawienia","moje-ikony-v1.txt");
        Directory.CreateDirectory(Folder);
        if(File.Exists(marker))return;
        var index=Index();
        void Add(string name,byte[]? data){
            if(data!=null)Store(name,data,index);
        }
        void Links(IEnumerable<FolderLink> links){
            foreach(var item in links){
                Add(item.Name,item.IconPng);
                if(item.Children!=null)Links(item.Children);
            }
        }
        foreach(var path in Files(Root)){
            if(Path.GetFileName(path).Equals("MF Launch Bar.ico",StringComparison.OrdinalIgnoreCase))continue;
            try{Add(Path.GetFileName(path),ImportIcon(path));}
            catch(Exception e)when(e is IOException or FormatException or NotSupportedException or ArgumentException or COMException){Program.Log(e);}
        }
        foreach(var entry in IconGallery.ReadHistory())Add(entry.Name,entry.Data);
        foreach(var bar in profile.Bars){
            Add(bar.PlacesName,bar.PlacesIcon);
            foreach(var look in bar.ButtonLooks.Values)Add(look.Name,look.Image);
            foreach(var group in bar.Bar.Groups){Add(group.Name,group.IconPng);Links(group.Folders);}
            Links(bar.Bar.Pins);
        }
        File.WriteAllText(marker,DateTime.UtcNow.ToString("O"));
    }

    internal static bool CanRemove(string path,byte[] expected)=>
        string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)),Folder,StringComparison.OrdinalIgnoreCase)
        && Supported(path) && File.Exists(path)
        && !File.GetAttributes(Folder).HasFlag(FileAttributes.ReparsePoint)
        && !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)
        && Id(ImportIcon(path))==Id(expected);
}