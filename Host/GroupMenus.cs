using System.Windows.Controls.Primitives;

public sealed class ColumnsPanel : Panel
{
    public static readonly DependencyProperty BreakProperty=DependencyProperty.RegisterAttached("Break",typeof(bool),typeof(ColumnsPanel),new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.AffectsParentMeasure));
    public static readonly DependencyProperty CountProperty=DependencyProperty.Register(nameof(Count),typeof(int),typeof(ColumnsPanel),new FrameworkPropertyMetadata(1,FrameworkPropertyMetadataOptions.AffectsMeasure));
    public int Count {get=>(int)GetValue(CountProperty);set=>SetValue(CountProperty,value);}
    readonly List<(UIElement element,Rect rect)> slots=[];
    protected override Size MeasureOverride(Size available)
    {
        slots.Clear();
        var children=InternalChildren.Cast<UIElement>().Where(x=>x.Visibility!=Visibility.Collapsed).ToArray();
        if(children.Length==0)return new Size();
        int max=(int)Math.Ceiling(children.Length/(double)Math.Clamp(Count,1,6));
        double x=0,y=0,width=0,height=0;
        int start=0;
        void Finish()
        {
            for(int j=start;j<slots.Count;j++)
            {
                var (item,area)=slots[j];
                area.Width=width;
                slots[j]=(item,area);
            }
            height=Math.Max(height,y);
            x+=width+8; width=y=0; start=slots.Count;
        }
        foreach(var item in children)
        {
            if(slots.Count>start && ((bool)item.GetValue(BreakProperty) || slots.Count-start>=max)) Finish();
            item.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            var size=item.DesiredSize;
            width=Math.Max(width,size.Width);
            slots.Add((item,new Rect(x,y,size.Width,size.Height)));
            y+=size.Height;
        }
        Finish();
        return new Size(Math.Max(0,x-8),height);
    }
    protected override Size ArrangeOverride(Size size)
    {
        foreach(var (item,area) in slots)item.Arrange(area);
        return size;
    }
}

sealed partial class Strip
{
    static void ApplyTypeface(Control target,LabelFont? font)
    {
        if(font==null)return;
        target.FontFamily=new FontFamily(font.Name);
        target.FontSize=Math.Clamp(font.Points,6,56)*4d/3;
        target.FontWeight=font.Style.HasFlag(System.Drawing.FontStyle.Bold)?FontWeights.Bold:FontWeights.Normal;
        target.FontStyle=font.Style.HasFlag(System.Drawing.FontStyle.Italic)?FontStyles.Italic:FontStyles.Normal;
    }
    static void Dress(Button btn,int size,int? bg,int? ink,string? font,byte[]? states)
    {
        if(bg.HasValue) btn.Background=Paint(bg.Value);
        if(ink.HasValue) btn.Foreground=Paint(ink.Value);
        if(!string.IsNullOrWhiteSpace(font))btn.FontFamily=new FontFamily(font);
        if(btn.Content is StackPanel row && row.Children[0] is Image image)
        {
            if(size>0) image.Width=image.Height=Math.Clamp(size,12,96);
            if(states!=null) Sprite(image,btn,states);
        }
    }
    static void Sprite(Image image,FrameworkElement owner,byte[] data)
    {
        var frames=Enumerable.Range(0,3).Select(i=>StateImage(data,3,i)).ToArray();
        image.Source=frames[0];
        owner.MouseEnter+=(_,_)=>image.Source=frames[1];
        owner.MouseLeave+=(_,_)=>image.Source=frames[0];
        owner.PreviewMouseLeftButtonDown+=(_,_)=>image.Source=frames[2];
        owner.PreviewMouseLeftButtonUp+=(_,_)=>image.Source=frames[owner.IsMouseOver?1:0];
    }
    void Entries(ItemsControl menu,List<FolderLink> links,FolderGroup group)
    {
        var panel=new FrameworkElementFactory(typeof(ColumnsPanel));
        panel.SetValue(ColumnsPanel.CountProperty, Math.Clamp(group.Columns,1,6));
        menu.ItemsPanel=new ItemsPanelTemplate(panel);
        var section=new List<FrameworkElement>();
        foreach(var link in links)
        {
            if(!preview && !Matches(link.Apps,activeApp,Running))continue;
            FrameworkElement entry;
            if(link.Divider)
            {
                section=[];
                var members=section;
                var title=link.Name;
                if(link.Spacer>0) entry=new Border{Height=Math.Clamp(link.Spacer,1,200)};
                else if(link.Collapsible)
                {
                    bool folded=false;
                    var item=new MenuItem{Header="−  "+title,StaysOpenOnClick=true};
                    StyleEntry(item);
                    item.Click+=(_,_)=>{
                        folded=!folded;
                        item.Header=(folded?"＋  ":"−  ")+title;
                        foreach(var child in members)child.Visibility=folded?Visibility.Collapsed:Visibility.Visible;
                    };
                    entry=item;
                }
                else entry=new Border{BorderBrush=Paint(group.Ink??MenuInk(l)),BorderThickness=link.VerticalLine?new Thickness(Math.Clamp(l.Menu.Line,1,8),0,0,0):new Thickness(0,Math.Clamp(l.Menu.Line,1,8),0,0),Margin=new Thickness(4),MinHeight=link.VerticalLine?16:2,
                    Child=title.Length==0?null:new TextBlock{Text=title,Margin=new Thickness(6,2,6,2),FontWeight=FontWeights.Bold,Foreground=Paint(group.Ink??MenuInk(l))}};
                if(link.Collapsible)
                {
                    var commands=Menu();
                    Add(commands,T("Uruchom sekcję","Run section"),()=>RunMany(links.Skip(links.IndexOf(link)+1).TakeWhile(x=>!x.Divider)));
                    entry.ContextMenu=commands;
                }
                menu.Items.Add(entry);
            }
            else
            {
                Append(menu,link,source:links);
                var item=(MenuItem)menu.Items[menu.Items.Count-1];
                entry=item;
                if(link.Children!=null)
                {
                    StyleSubmenu(item,link.Name);
                    Entries(item,link.Children,group);
                    if(!item.HasItems)item.Items.Add(new MenuItem{Header=UiText.Get("(puste)"),IsEnabled=false});
                }
                if(link.Ink is int color)item.Foreground=Paint(color);
                else if(group.Ink is int gc)item.Foreground=Paint(gc);
                if(link.Background is int bg)item.Background=Paint(bg);
                if(!string.IsNullOrWhiteSpace(link.Font??group.Font))item.FontFamily=new FontFamily((link.Font??group.Font)!);
                ApplyTypeface(item,link.Typeface ?? (link.Font==null?group.Typeface:null));
                if(item.Icon is Image image)
                {
                    if(link.Size>0)image.Width=image.Height=Math.Clamp(link.Size,12,96);
                    if(link.States!=null)Sprite(image,item,link.States);
                }
                int mode=link.ViewMode==0?group.ViewMode:link.ViewMode;
                if(mode==3)
                {
                    Thumbnail(item,link);
                    item.SubmenuOpened+=(_,e)=>{
                        if(e.OriginalSource!=item || ActiveActions==item || link.Children!=null)return;
                        foreach(var child in item.Items.OfType<MenuItem>())
                            if(child.DataContext is FolderLink file)Thumbnail(child,file);
                    };
                }
                if(mode==2 || mode==0 && (link.IconOnly || group.IconOnly)){item.Header=null;if(l.Tips && item.ToolTip==null)item.ToolTip=link.Name;}
                section.Add(item);
                
            }
            if(link.BreakBefore)entry.SetValue(ColumnsPanel.BreakProperty,true);
        }
        if(menu is not MenuItem)AcceptDrag(menu);
        menu.Drop+=(_,e)=>DropHere(e,links,links.Count);
        if(menu.Tag is Grid frame && group.Wallpaper!=null)
            frame.Children.Add(new Border{Background=new ImageBrush(Decode(group.Wallpaper)){Stretch=Stretch.UniformToFill},IsHitTestVisible=false,Opacity=.65});
    }
}
sealed partial class Strip
{
    static (List<FolderLink> source, FolderLink link,string key,Action? save)? drag;
    static bool Contains(FolderLink node,List<FolderLink> list) => node.Children!=null &&
        (node.Children==list || node.Children.Any(x=>Contains(x,list)));
    void WireDrag(MenuItem item,List<FolderLink> list,FolderLink link,Action? save,Func<List<FolderLink>> read)
    {
        Point? start=null;
        item.PreviewMouseLeftButtonDown+=(_,e)=>{start=new Rect(item.RenderSize).Contains(e.GetPosition(item))?e.GetPosition(item):null;};
        item.PreviewMouseLeftButtonUp+=(_,_)=>start=null;
        item.PreviewMouseMove+=(_,e)=>{
            if(l.Menu.Locked || start==null || e.LeftButton!=MouseButtonState.Pressed || (e.GetPosition(item)-start.Value).Length<7)return;
            start=null;
            string key="MF."+Guid.NewGuid().ToString("N");
            drag=(list,link,key,save);
            try{
                // Release menu capture so that WPF can route the drag to a different group.
                if(Mouse.Captured!=null)Mouse.Capture(null);
                DragDrop.DoDragDrop(item,new DataObject(key,key),DragDropEffects.Move|DragDropEffects.Copy);
            }
            finally{drag=null;}
        };
        AcceptDrag(item,()=>{
            if(item.HasItems)item.IsSubmenuOpen=true;
        });
        item.Drop+=(_,e)=>{
            if(link.Children!=null)DropHere(e,link.Children,link.Children.Count,save);
            else if(link.Tlb && link.Browse)
            {
                Safe(()=>{
                    var children=read();
                    DropHere(e,children,children.Count,TlbImport.Localize(list,link,children,save),link,list);
                });
                if(!e.Handled){e.Handled=true;e.Effects=DragDropEffects.None;}
            }
            else DropHere(e,list,list.IndexOf(link)+(e.GetPosition(item).Y>item.ActualHeight/2?1:0),save);
        };
    }
    event Action? RefreshFloating;
    void FloatMenu(FolderGroup group)
    {
        var frame=Frame(l,true);
        var displayed=JsonSerializer.Serialize(group);
        var panel=new DockPanel{Margin=new Thickness(10)};
        var caption=new DockPanel{Background=Paint(0x163450)};
        DockPanel.SetDock(caption,Dock.Top);
        var win=new Window{Title=group.Name,ShowInTaskbar=false,WindowStyle=WindowStyle.None,AllowsTransparency=true,
            Background=Brushes.Transparent,ResizeMode=ResizeMode.CanResizeWithGrip,Width=320,Height=440,Topmost=true,
            Content=frame,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var top=new CheckBox{IsChecked=true,VerticalAlignment=VerticalAlignment.Center,ToolTip=UiText.Get("Zawsze na wierzchu")};
        top.Click+=(_,_)=>win.Topmost=top.IsChecked==true;
        var close=Btn("×",win.Close);
        DockPanel.SetDock(close,Dock.Right);
        caption.Children.Add(close);caption.Children.Add(top);
        var name=new TextBlock{Text=group.Name,Foreground=Brushes.White,Margin=new Thickness(8),FontWeight=FontWeights.SemiBold};
        DockMenu(win,name,caption);
        caption.Children.Add(name);
        panel.Children.Add(caption);
        var menu=new Menu{Background=Brushes.Transparent,Foreground=Paint(MenuInk(l))};
        Entries(menu,group.Folders,group);
        panel.Children.Add(new ScrollViewer{Content=menu,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto});
        frame.Children.Add(panel);
        var owner=Window.GetWindow(View);
        if(owner!=null)win.Owner=owner;
        void Refresh()
        {
            var current=b.Groups.FirstOrDefault(x=>x.BarId==group.BarId);
            if(current==null){win.Close();return;}
            string state=JsonSerializer.Serialize(current);
            if(displayed==state && current==group)return;
            displayed=state;
            group=current;
            name.Text=win.Title=current.Name;
            var fresh=new Menu{Background=Brushes.Transparent,Foreground=Paint(MenuInk(l))};
            Entries(fresh,group.Folders,group);
            ((ScrollViewer)panel.Children[1]).Content=fresh;
        }
        RefreshFloating+=Refresh;
        win.Closed+=(_,_)=>RefreshFloating-=Refresh;
        win.Show();
    }
}
