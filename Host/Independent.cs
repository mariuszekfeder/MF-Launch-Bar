using System.Security.Cryptography;

internal static class Independent
{
    internal static int Convert(List<FolderLink> links,int depth=0)
    {
        if(depth>24)throw new IOException(T("Zbyt wiele poziomów menu.","Too many submenu levels."));
        int count=0;
        for(int i=0;i<links.Count;i++)
        {
            var item=links[i];
            if(item.Divider)continue;
            if(item.Children!=null || item.Tlb && item.Browse)
            {
                // A saved branch may intentionally omit files still present on disk.
                var children=item.Children??TlbImport.Read(item.Path);
                count+=Convert(children,depth+1);
                links[i]=item with{Children=children,Tlb=false,Path="",Browse=false};
                continue;
            }
            if(item.Browse || Path.GetExtension(item.Path).ToLowerInvariant() is not (".lnk" or ".url" or ".appref-ms"))continue;
            string copy=StoredShortcut.Keep(item.Path);
            if(!File.Exists(copy) || !SHA256.HashData(File.ReadAllBytes(item.Path)).SequenceEqual(SHA256.HashData(File.ReadAllBytes(copy))))
                throw new IOException(T("Błąd weryfikacji kopii · ","Copy validation failed · ")+item.Name);
            string before=Strip.TargetPath(item.Path,out var args);
            string after=Strip.TargetPath(copy,out var copiedArgs);
            if((before!=item.Path && !before.Equals(after,StringComparison.OrdinalIgnoreCase)) || args!=copiedArgs)
                throw new IOException(T("Zmienił się cel skrótu · ","Shortcut target changed · ")+item.Name);
            byte[]? icon=item.IconPng;
            if(icon==null && (item.Tlb || item.Path.StartsWith(TlbImport.QuickLaunch,StringComparison.OrdinalIgnoreCase)) && UI.Icon(item.Path,false,32).Source is BitmapSource bmp)
            {
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
                using var buffer=new MemoryStream();png.Save(buffer);icon=buffer.ToArray();
            }
            if(item.Path!=copy)count++;
            links[i]=item with{Path=copy,IconPng=icon,Tlb=false};
        }
        return count;
    }

    internal static Profile Migrate(Profile original)
    {
        var next=Profile.Clone(original);
        foreach(var layout in next.Bars)
        {
            var before=ShortcutScan.Run(layout.Bar,true);
            if(before.Warnings.Count!=0)throw new IOException(string.Join("\n",before.Warnings));
            foreach(var group in layout.Bar.Groups)Convert(group.Folders);
            foreach(var pin in layout.Bar.Pins.Where(p=>!p.Browse && !p.Divider).ToArray())
            {
                var one=new List<FolderLink>{pin};
                Convert(one);
                layout.Bar.Pins[layout.Bar.Pins.IndexOf(pin)]=one[0];
            }
            var after=ShortcutScan.Run(layout.Bar,true);
            if(after.Warnings.Count!=0 || !before.Entries.Select(x=>(x.Section,x.Item.Name)).SequenceEqual(after.Entries.Select(x=>(x.Section,x.Item.Name))))
                throw new InvalidDataException(T("Zmiana kolejności lub liczby pozycji.","Item order or count changed."));
        }
        return Profile.Parse(JsonSerializer.Serialize(next));
    }
}

public partial class Editor
{
    void Import26(bool sync)
    {
        var dialog=new Microsoft.Win32.OpenFolderDialog{Title=Get("Wybierz foldery ze skrótami"),Multiselect=true,InitialDirectory=TlbImport.QuickLaunch};
        if(dialog.ShowDialog(this)!=true)return;
        var copy=Profile.Clone(l);
        int selected=group;
        foreach(var path in dialog.FolderNames)
        {
            var name=new DirectoryInfo(path).Name;
            var links=sync ? new List<FolderLink>{new(name,path,true,Tlb:true)} : TlbImport.Read(path);
            if(!sync)Independent.Convert(links);
            if(copy.Bar.Groups.Any(g=>g.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))
            {
                int n=2;while(copy.Bar.Groups.Any(g=>g.Name==name+" ("+n+")"))n++;
                name+=" ("+n+")";
            }
            selected=copy.Bar.Groups.Count;
            copy.Bar.Groups.Add(new(name,links));
        }
        copy.Opt("Grupy").Enabled=true;
        draft.Bars[index]=copy;group=selected;branch.Clear();liveFolders.Clear();RefreshPage();
    }
    void IndependentGroup(int n)
    {
        var g=b.Groups[n];
        if(!Confirm(T("Zapisać własne kopie skrótów i wszystkich podmenu grupy? Pliki źródłowe pozostaną bez zmian.",
            "Store independent copies of all shortcuts and submenus in this group? Source files will be unchanged.")+"\n"+g.Name))return;
        var copy=Profile.Clone(g);
        var count=Independent.Convert(copy.Folders);
        b.Groups[n]=copy;branch.Clear();liveFolders.Clear();RefreshPage();
        Status.Text=T("Skopiowano skróty · ","Shortcuts copied · ")+count+T(" · kliknij Zastosuj"," · click Apply");
    }
}
