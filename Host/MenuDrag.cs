sealed partial class Strip
{
    readonly DispatcherTimer hoverTimer = new(){Interval=TimeSpan.FromMilliseconds(50)};
    FrameworkElement? hoverTarget;
    Action? hoverOpen;
    long hoverStart;
    ContextMenu? dragMenu;
    bool DragBusy => hoverTarget!=null || dragMenu!=null;

    void EndHover()
    {
        hoverTimer.Stop();
        hoverTarget=null;
        hoverOpen=null;
        var old=dragMenu;
        dragMenu=null;
        if(old!=null)old.IsOpen=false;
    }

    void TickHover(object? sender,EventArgs e)
    {
        if(Forms.Control.MouseButtons==Forms.MouseButtons.None){EndHover();return;}
        if(hoverTarget is not { } target)return;
        var p=Forms.Cursor.Position;
        if(!target.IsVisible || PresentationSource.FromVisual(target)==null ||
            !new Rect(target.RenderSize).Contains(target.PointFromScreen(new Point(p.X,p.Y))))
        {
            hoverTarget=null;
            hoverOpen=null;
            if(dragMenu==null)hoverTimer.Stop();
            return;
        }
        AdvanceHover(Environment.TickCount64-hoverStart);
    }

    void AdvanceHover(long elapsed)
    {
        if(hoverOpen!=null && elapsed>=Math.Clamp(l.MenuHoverDelay,100,1800))
        {
            var open=hoverOpen;
            hoverOpen=null;
            Safe(open);
        }
    }

    DragDropEffects Effect(DragEventArgs e)
    {
        if(l.Menu.Locked || moving!=null)return DragDropEffects.None;
        if(drag is { } d && e.Data.GetDataPresent(d.key))
            return e.AllowedEffects & (e.KeyStates.HasFlag(DragDropKeyStates.ControlKey)?DragDropEffects.Copy:DragDropEffects.Move);
        if(!e.Data.GetDataPresent(DataFormats.FileDrop))return DragDropEffects.None;
        return e.AllowedEffects.HasFlag(DragDropEffects.Link)?DragDropEffects.Link:e.AllowedEffects & DragDropEffects.Copy;
    }

    void AcceptDrag(FrameworkElement element,Action? open=null)
    {
        element.AllowDrop=true;
        element.DragEnter+=Over;
        element.DragOver+=Over;
        void Over(object sender,DragEventArgs e)
        {
            e.Effects=Effect(e);
            e.Handled=true;
            if(e.Effects==DragDropEffects.None || hoverTarget==element)return;
            hoverTarget=element;
            hoverStart=Environment.TickCount64;
            hoverOpen=open;
            hoverTimer.Start();
        }
    }

    void HoverGroup(Button button,FolderGroup group)
    {
        AcceptDrag(button,()=>{
            if(dragMenu?.PlacementTarget==button && dragMenu.IsOpen)return;
            if(dragMenu!=null)dragMenu.IsOpen=false;
            var menu=Group(group);
            // Explorer retains mouse capture throughout the drag.
            menu.StaysOpen=true;
            dragMenu=menu;
            menu.Closed+=(_,_)=>{if(dragMenu==menu)dragMenu=null;};
            Show(button,menu);
        });
        button.Drop+=(_,e)=>DropHere(e,group.Folders,group.Folders.Count);
    }

    internal static bool InsertFiles(List<FolderLink> target,int index,string[] files,bool clean=true)
    {
        var known=new HashSet<string>(target.Select(x=>x.Path),StringComparer.OrdinalIgnoreCase);
        var added=files.Where(x=>!string.IsNullOrWhiteSpace(x) && !known.Contains(x)).Select(StoredShortcut.Keep).Where(known.Add).Select(path=>{
            return NewLink(path,clean);
        }).ToList();
        if(added.Count==0)return false;
        target.InsertRange(Math.Clamp(index,0,target.Count),added);
        return true;
    }

    void DropHere(DragEventArgs e,List<FolderLink> target,int index,Action? persist=null,FolderLink? destination=null,List<FolderLink>? parent=null)
    {
        if(e.Handled)return;
        var effect=Effect(e);
        e.Handled=true;
        e.Effects=DragDropEffects.None;
        EndHover();
        if(effect==DragDropEffects.None || !Access.Check())return;
        if(effect==DragDropEffects.Copy && drag is { } copy && e.Data.GetDataPresent(copy.key))
        {
            if((copy.link==destination && copy.source==parent) || Contains(copy.link,target) || target==b.Pins && copy.link.Children!=null)return;
            target.Insert(Math.Clamp(index,0,target.Count),Duplicate(copy.link));
        }
        else if(effect==DragDropEffects.Move && drag is { } d)
        {
            if((target==b.Pins && d.link.Children!=null) || Contains(d.link,target) || (d.link==destination && d.source==parent))return;
            int old=d.source.IndexOf(d.link);
            if(old<0)return;
            d.source.RemoveAt(old);
            if(d.source==target && old<index)index--;
            target.Insert(Math.Clamp(index,0,target.Count),d.link);
            if(d.save!=persist)d.save?.Invoke();
        }
        else if(e.Data.GetData(DataFormats.FileDrop) is not string[] paths || !InsertFiles(target,index,paths,l.Menu.Clean))return;
        persist?.Invoke();
        e.Effects=effect;
        Program.SaveLater();
    }
}

// Allow diagonal travel over neighbouring rows while a submenu is open.
sealed class StableMenuItem(Layout layout) : MenuItem
{
    DispatcherTimer? pending;
    bool waiting;
    protected override void OnMouseEnter(MouseEventArgs e)
    {
        bool switching = ItemsControl.ItemsControlFromItemContainer(this) is { } owner &&
            owner.Items.OfType<MenuItem>().Any(other=>other!=this && other.IsSubmenuOpen);
        if(switching || HasItems && layout.Menu.OpenDelay>0)
        {
            waiting=true;
            pending=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(Math.Clamp(switching?layout.MenuSwitchDelay:layout.Menu.OpenDelay,1,3000))};
            pending.Tick+=(_,_)=>{
                CancelDelay();
                if(!IsVisible || !IsMouseOver)return;
                base.OnMouseEnter(e);
                if(HasItems)IsSubmenuOpen=true;
            };
            pending.Start();
        }
        else base.OnMouseEnter(e);
    }
    void CancelDelay(){pending?.Stop();pending=null;waiting=false;}
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if(!waiting)base.OnMouseMove(e);
    }
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        CancelDelay();
        if(!IsSubmenuOpen)base.OnMouseLeave(e);
    }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        CancelDelay();
        base.OnMouseLeftButtonDown(e);
    }
}
