sealed partial class Strip
{
    void VirtualCommands(MenuItem create,Action<FolderLink> insert)
    {
        var virtuals=Sub(create,T("Folder wirtualny","Virtual folder"));
        string[] labels=[T("Panel sterowania","Control Panel"),T("Drukarki","Printers"),T("Sieć","Network"),T("Ten komputer","This PC")];
        int i=0;
        foreach(var path in SystemFolders.Keys)
        {
            string label=labels[i++];
            Add(virtuals,label,()=>insert(new(label,path,true)));
        }
        Add(virtuals,T("Folder sieciowy…","Network folder…"),()=>{
            var d=new Microsoft.Win32.OpenFolderDialog();
            if(d.ShowDialog()==true)insert(NewLink(d.FolderName));
        });
    }
    void ShellEntries(MenuItem item,string path)
    {
        item.Items.Clear();
        Add(item,T("Otwórz folder","Open folder"),()=>Open("explorer.exe",path));
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
        try
        {
            dynamic folder=shell.NameSpace(path);
            if(folder==null)return;
            foreach(dynamic child in folder.Items())
            {
                string name=child.Name;
                string target=child.Path;
                var entry=Add(item,name,()=>Open("explorer.exe",target.StartsWith("::")?"shell:"+target:"\""+target+"\""));
                entry.Icon=Icon(target,false,l.MenuSize);
            }
        }
        finally{Marshal.ReleaseComObject(shell);}
    }
}