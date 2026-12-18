using System.Windows.Controls.Primitives;

sealed partial class Strip
{
    internal void FileActions(ContextMenu menu, FolderLink link, List<FolderLink>? source, Action? save)
    {
        bool directory=Directory.Exists(link.Path);
        bool exists=directory || File.Exists(link.Path);
        var start=menu.Items.Count;
        ExtraCommands(menu,link,source,save);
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
        if(source!=null && !l.Menu.Locked)
        {
            if(!directory && link.Children==null)
                Add(menu,UiText.Get("Wskaż inny plik…"),()=>Change(false));
            Add(menu,link.Children!=null || directory?UiText.Get("Odepnij podmenu"):UiText.Get("Odepnij skrót"),()=>Change(true));
        }
        if(!exists){OrderCommands(menu,start);return;}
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
        OrderCommands(menu,start);
    }

    internal MenuItem? ActiveActions { get; private set; }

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

            FileActions(actions,link,source,save);
            if(actions.Items.Count==0)return;
            if (ActiveActions == item) return;
            if (ActiveActions is { } previous) previous.IsSubmenuOpen = false;

            // Keep the command list in the same WPF menu and mouse capture.
            item.IsSubmenuOpen = false;
            var original = item.Items.Cast<object>().ToArray();
            var background = item.Background;
            var padding = item.Padding;
            var frame = item.Tag;
            item.Items.Clear();
            ActiveActions = item;
            item.Background = Paint(l.Highlight);
            item.Padding = MenuInsets(null);
            item.Tag = MenuFrame(null, () => item.IsSubmenuOpen = false);
            item.Items.Add(new TextBlock {
                Text = link.Name, ToolTip = link.Name, MaxWidth = 350,
                TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = FontWeights.Bold,
                Foreground = item.Foreground, Margin = new Thickness(7, 5, 7, 5)
            });
            item.Items.Add(new Separator());
            var commands = actions.Items.Cast<object>().ToArray();
            actions.Items.Clear();
            foreach (var command in commands) item.Items.Add(command);

            void Restore(object sender, RoutedEventArgs args)
            {
                if (args.OriginalSource != item) return;
                item.SubmenuClosed -= Restore;
                item.Unloaded -= Restore;
                item.Items.Clear();
                foreach (var entry in original) item.Items.Add(entry);
                item.Background = background;
                item.Padding = padding;
                item.Tag = frame;
                if (ActiveActions == item) ActiveActions = null;
            }
            item.SubmenuClosed += Restore;
            item.Unloaded += Restore;
            item.Focus();
            item.IsSubmenuOpen = true;
        };
    }
}