public partial class Editor
{
    internal static bool MoveEntry(List<FolderLink> source,FolderLink entry,List<FolderLink> target,int index,bool copy)
    {
        bool Owns(FolderLink node)=>node.Children!=null && (node.Children==target || node.Children.Any(Owns));
        if(Owns(entry))return false;
        int n=source.IndexOf(entry);
        if(n<0)return false;
        if(!copy)
        {
            source.RemoveAt(n);
            if(source==target && n<index)index--;
        }
        target.Insert(Math.Clamp(index,0,target.Count),copy?Strip.Duplicate(entry):entry);
        return true;
    }
    void Organize()
    {
        if(l.Menu.Locked)return;
        var groups=Profile.Clone(b.Groups);
        var win=new Window{Owner=this,Title=T("Organizuj grupy i podmenu","Organize groups and submenus"),Width=630,Height=Math.Min(720,SystemParameters.WorkArea.Height-20),WindowStartupLocation=WindowStartupLocation.CenterOwner};
        var tree=new TreeView{Padding=new Thickness(10),AllowDrop=true};
        var root=new DockPanel{Margin=new Thickness(16)};
        win.Content=root;
        var help=new TextBlock{Text=T("Przeciągnij wpis na grupę, podmenu lub przed inny wpis. Ctrl kopiuje. Prawy przycisk otwiera polecenia. Foldery synchronizowane można przenosić w całości.",
            "Drop onto a group, submenu or before an entry. Ctrl copies. Right-click for commands. Synced folders move as a unit."),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};
        DockPanel.SetDock(help,Dock.Top);root.Children.Add(help);
        var buttons=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,10,0,0)};
        DockPanel.SetDock(buttons,Dock.Bottom);root.Children.Add(buttons);root.Children.Add(tree);
        buttons.Children.Add(Btn(Get("Anuluj"),()=>win.DialogResult=false));
        buttons.Children.Add(Btn("OK",()=>win.DialogResult=true));
        string format="MFLB.Tree."+Guid.NewGuid().ToString("N");
        (List<FolderLink> list,FolderLink item)? movingItem=null;
        void PopulateTree()
        {
            tree.Items.Clear();
            foreach(var group in groups)
            {
                var node=new TreeViewItem{Header=group.Name,FontWeight=FontWeights.SemiBold,IsExpanded=true};
                tree.Items.Add(node);WireNode(node,group.Folders,null);
                Fill(node,group.Folders);
            }
        }
        void Fill(TreeViewItem parent,List<FolderLink> list)
        {
            foreach(var link in list)
            {
                var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(2,3,2,3)};
                if(!link.Divider)row.Children.Add(UI.Icon(link.Path,link.Children!=null || link.Browse,21,link.IconPng));
                row.Children.Add(new TextBlock{Text=link.Divider?"────  "+link.Name:link.Name+(link.Tlb&&link.Browse&&link.Children==null?"  ↻":""),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(7,0,0,0)});
                var node=new TreeViewItem{Header=row,FontWeight=FontWeights.Normal,IsExpanded=true};
                parent.Items.Add(node);
                WireNode(node,list,link);
                if(link.Children!=null)Fill(node,link.Children);
            }
        }
        void WireNode(TreeViewItem node,List<FolderLink> list,FolderLink? link)
        {
            var target=link?.Children??list;
            int Slot()=>link==null || link.Children!=null?target.Count:list.IndexOf(link);
            Point? start=null;
            node.MouseLeftButtonDown+=(_,e)=>{if(link!=null && node.IsSelected)start=e.GetPosition(node);};
            node.AddHandler(TreeViewItem.PreviewMouseLeftButtonDownEvent,new MouseButtonEventHandler((_,e)=>{
                start=e.GetPosition(node).Y<29?e.GetPosition(node):null;
            }),true);
            node.MouseMove+=(_,e)=>{
                if(link==null || start is not Point p || e.LeftButton!=MouseButtonState.Pressed || (p-e.GetPosition(node)).Length<7)return;
                start=null;e.Handled=true;
                movingItem=(list,link);
                try{DragDrop.DoDragDrop(node,new DataObject(format,format),DragDropEffects.Copy|DragDropEffects.Move);}
                finally{movingItem=null;}
            };
            node.DragOver+=(_,e)=>{
                e.Handled=true;
                e.Effects=e.Data.GetDataPresent(format)?(e.KeyStates.HasFlag(DragDropKeyStates.ControlKey)?DragDropEffects.Copy:DragDropEffects.Move):
                    e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
                node.IsSelected=true;
            };
            node.Drop+=(_,e)=>{
                e.Handled=true;
                Safe(()=>{
                    if(movingItem is {} d && e.Data.GetDataPresent(format))
                    {
                        if(d.item==link || !MoveEntry(d.list,d.item,target,Slot(),e.KeyStates.HasFlag(DragDropKeyStates.ControlKey)))return;
                    }
                    else if(e.Data.GetData(DataFormats.FileDrop) is not string[] paths || !Strip.InsertFiles(target,Slot(),paths,l.Menu.Clean))return;
                    PopulateTree();
                });
            };
            var menu=new ContextMenu();
            node.ContextMenu=menu;
            node.MouseRightButtonDown+=(_,e)=>{node.IsSelected=true;e.Handled=true;};
            void Command(string name,Action action)
            {
                var option=new MenuItem{Header=name};
                option.Click+=(_,_)=>Safe(()=>{action();PopulateTree();});menu.Items.Add(option);
            }
            if(link!=null)
            {
                if(!link.Divider)Command(T("Właściwości skrótu…","Shortcut properties…"),()=>{
                    if(LinkDialog.Edit(link) is {} next)list[list.IndexOf(link)]=next;
                });
                Command(T("Utwórz duplikat","Duplicate"),()=>list.Insert(list.IndexOf(link)+1,Strip.Duplicate(link)));
                Command(Get("Odepnij"),()=>{if(Confirm(Get("Odepnij")+" · "+link.Name+"?"))list.Remove(link);});
            }
            if(link==null || link.Children!=null)
                Command(T("Dodaj podmenu…","Add submenu…"),()=>{
                    var name=Microsoft.VisualBasic.Interaction.InputBox(Get("Nazwa"),"MF Launch Bar").Trim();
                    if(name!="")target.Add(new(name,""){Children=[]});
                });
        }
        PopulateTree();
        if(win.ShowDialog()==true)
        {
            b.Groups=groups;branch.Clear();liveFolders.Clear();RefreshPage();
        }
    }
}
