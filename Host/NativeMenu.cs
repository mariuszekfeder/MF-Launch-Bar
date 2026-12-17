using System.Windows.Controls.Primitives;
static class NativeMenu
{
    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellFolder
    {
        void ParseDisplayName(); void EnumObjects(); void BindToObject(); void BindToStorage();
        void CompareIDs(); void CreateViewObject(); void GetAttributesOf();
        void GetUIObjectOf(nint hwnd,uint count,ref nint item,ref Guid iid,nint reserved,[MarshalAs(UnmanagedType.Interface)] out IContextMenu result);
    }
    [ComImport, Guid("000214E4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu
    {
        [PreserveSig] int QueryContextMenu(nint menu,uint index,uint first,uint last,uint flags);
        void InvokeCommand(ref InvokeInfo command);
    }
    [StructLayout(LayoutKind.Sequential)]
    struct InvokeInfo
    {
        public int size,mask;
        public nint owner,verb,args,dir;
        public int show,hotkey;
        public nint icon,title,verbW,argsW,dirW,titleW;
        public int x,y;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern int SHParseDisplayName(string name,nint ctx,out nint pidl,uint attr,nint attrs);
    [DllImport("shell32.dll")] static extern int SHBindToParent(nint id,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IShellFolder folder,out nint child);
    [DllImport("user32.dll")] static extern nint CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll")] static extern int TrackPopupMenuEx(nint menu,uint flags,int x,int y,nint hwnd,nint param);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint hwnd);
    internal static void Show(string path,nint hwnd,int x,int y,bool test=false)
    {
        Marshal.ThrowExceptionForHR(SHParseDisplayName(path,0,out var pidl,0,0));
        IShellFolder? folder=null;
        IContextMenu? shell=null;
        nint menu=CreatePopupMenu();
        try
        {
            var iid=typeof(IShellFolder).GUID;
            Marshal.ThrowExceptionForHR(SHBindToParent(pidl,ref iid,out folder,out var child));
            iid=typeof(IContextMenu).GUID;
            folder.GetUIObjectOf(hwnd,1,ref child,ref iid,0,out shell);
            Marshal.ThrowExceptionForHR(shell.QueryContextMenu(menu,0,1,0x7fff,0));
            if(test)return;
            SetForegroundWindow(hwnd);
            int id=TrackPopupMenuEx(menu,0x102,x,y,hwnd,0);
            if(id>0)
            {
                var info=new InvokeInfo{size=Marshal.SizeOf<InvokeInfo>(),mask=0x4000|0x20000000|0x100,
                    owner=hwnd,verb=id-1,verbW=id-1,show=1,x=x,y=y};
                try{shell.InvokeCommand(ref info);}
                catch(COMException error) when((uint)error.HResult is 0x80270000u or 0x800704C7u)
                {
                    Program.Notify(UiText.Get("Windows anulował operację. Aby usunąć tylko wpis paska, wybierz „Odepnij skrót”."));
                }
            }
        }
        finally
        {
            DestroyMenu(menu);
            if(shell!=null)Marshal.ReleaseComObject(shell);
            if(folder!=null)Marshal.ReleaseComObject(folder);
            Marshal.FreeCoTaskMem(pidl);
        }
    }
}
