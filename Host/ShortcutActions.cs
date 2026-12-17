using System.Windows.Controls.Primitives;

sealed partial class Strip
{
    internal void FileActions(ContextMenu menu, FolderLink link, List<FolderLink>? source, Action? save)
    {
        bool directory=Directory.Exists(link.Path);
        bool exists=directory || File.Exists(link.Path);
        void Change(bool remove)
        {
            if(source==null || !Access.Check())return;
            int index=source.FindIndex(x=>x.BarId==link.BarId);
            if(index<0)return;
            if(remove)
            {
                if((directory || link.Children!=null) && MessageBox.Show(UiText.Format("Odpiąć „{link.Name}” wraz z podmenu? Pliki na dysku pozostaną bez zmian.", "Odpiąć „{0}” wraz z podmenu? Pliki na dysku pozostaną bez zmian.", link.Name),
                    "MF Launch Bar",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                source.RemoveAt(index);
            }
            else
            {
                if(Editor.PickReplacement() is not string path)return;
                source[index]=Editor.ReplaceFile(link,path);
            }
            save?.Invoke();
            Program.SaveLater();
        }
        if(source!=null)
        {
            if(!directory && link.Children==null)
                Add(menu,UiText.Get("Wskaż inny plik…"),()=>Change(false));
            Add(menu,link.Children!=null || directory?UiText.Get("Odepnij podmenu"):UiText.Get("Odepnij skrót"),()=>Change(true));
        }
        if(!exists)return;
        Add(menu,UiText.Get("Pokaż w Eksploratorze"),()=>Open("explorer.exe","/select,\""+link.Path+"\""));
        Add(menu,UiText.Get("Menu systemowe Windows…"),()=>{
            var point=Forms.Cursor.Position;
            View.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>Safe(()=>{
                var owner=Window.GetWindow(View);
                if(owner==null)return;
                menus++;
                try{NativeMenu.Show(link.Path,new WindowInteropHelper(owner).Handle,point.X,point.Y);}
                finally{menus--;}
            })));
        });
    }

    internal ContextMenu? ActiveActions { get; private set; }

    void AttachActions(MenuItem item,FolderLink link,List<FolderLink>? source,Action? save)
    {
        bool Target(MouseButtonEventArgs e)
        {
            var node=e.OriginalSource as DependencyObject;
            while(node!=null && node is not MenuItem)
                node=node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
            return node==item;
        }
        item.PreviewMouseRightButtonDown+=(_,e)=>{
            if(Target(e))e.Handled=true;
        };
        item.PreviewMouseRightButtonUp+=(_,e)=>{
            if(e.Handled || !Target(e))return;
            e.Handled=true;
            var actions=Menu();
            if(link.Children==null && (Directory.Exists(link.Path) || File.Exists(link.Path)))
                Add(actions,UiText.Get("Otwórz"),()=>Open(link.Path,link.Arguments));
            FileActions(actions,link,source,save);
            if(actions.Items.Count==0)return;
            ItemsControl? parent=item;
            while(parent is MenuItem node)
            {
                parent=ItemsControl.ItemsControlFromItemContainer(node);
                node.IsSubmenuOpen=false;
            }
            if(parent is ContextMenu root)root.IsOpen=false;
            ActiveActions=actions;
            actions.Closed+=(_,_)=>{if(ActiveActions==actions)ActiveActions=null;};
            actions.Placement=PlacementMode.MousePoint;
            if(View.IsLoaded)actions.PlacementTarget=View;
            View.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>actions.IsOpen=true));
        };
    }
}
