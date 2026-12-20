sealed partial class Strip
{
    // WPF sends mouse events to the open ContextMenu while it owns capture.
    // Track only menus opened by hovering, leaving clicks and drag/drop alone.
    [DllImport("user32.dll")] static extern nint WindowFromPoint(System.Drawing.Point point);
    readonly DispatcherTimer switchTimer=new(){Interval=TimeSpan.FromMilliseconds(40)};
    ContextMenu? autoMenu;
    Button? candidate;
    long candidateSince;
    long outsideSince;

    void WatchButton(Button button)
    {
        if(preview || Busy || switchTimer.IsEnabled || Program.Editing)return;
        candidate=button;
        candidateSince=Environment.TickCount64;
        switchTimer.Start();
    }

    void StopWatching()
    {
        switchTimer.Stop();
        candidate=null;
        outsideSince=0;
        var old=autoMenu;
        autoMenu=null; pinnedHover=false;
        if(old!=null)old.IsOpen=false;
    }

    Button? ButtonUnderPointer(Point point)
    {
        var node=View.InputHitTest(point) as DependencyObject;
        while(node!=null && node!=View)
        {
            if(node is Button btn && btn.IsEnabled)return btn;
            node=node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node);
        }
        return null;
    }

    // The WPF popup owns capture. An outside press normally only dismisses it.
    // Forward only left presses over a drive on this bar, using the current hit
    // rather than PlacementTarget (switching to another drive has a delay).
    void OutsideHoverMenu(object sender,MouseButtonEventArgs e)
    {
        if(e.ChangedButton!=MouseButton.Left || sender is not ContextMenu menu ||
           !View.IsVisible || PresentationSource.FromVisual(View) is not HwndSource source)return;
        var pixel=Forms.Cursor.Position;
        if(WindowFromPoint(pixel)!=source.Handle)return;
        var here=View.PointFromScreen(new Point(pixel.X,pixel.Y));
        if(ForwardDriveClick(menu,here))e.Handled=true;
    }

    bool ForwardDriveClick(ContextMenu menu,Point here)
    {
        if(Program.Editing || DragBusy || ActiveActions!=null ||
           (autoMenu!=null && autoMenu!=menu) || !new Rect(View.RenderSize).Contains(here) ||
           ButtonUnderPointer(here) is not Button {Tag:DriveSpace drive} button)return false;
        StopWatching();
        // Let WPF release popup capture before dispatching the existing drive action.
        View.Dispatcher.InvokeAsync(()=>{
            if(button.IsVisible && button.IsEnabled && !Program.Editing &&
                button.Tag is DriveSpace current && current.Root==drive.Root)
                Safe(()=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button)));
        },DispatcherPriority.Input);
        return true;
    }

    bool pinnedHover;
    static bool OverPopup(ItemsControl root,nint hwnd)
    {
        if(hwnd==0)return false;
        if(PresentationSource.FromVisual(root) is HwndSource source && source.Handle==hwnd)return true;
        foreach(var entry in root.Items.OfType<MenuItem>().Where(i=>i.IsSubmenuOpen))
        {
            if(entry.Template?.FindName("PART_Popup",entry) is System.Windows.Controls.Primitives.Popup {Child:Visual child} &&
                PresentationSource.FromVisual(child) is HwndSource part && part.Handle==hwnd)return true;
            if(OverPopup(entry,hwnd))return true;
        }
        return false;
    }
    void FollowPointer(object? sender,EventArgs args)
    {
        if(!View.IsVisible || PresentationSource.FromVisual(View) is not HwndSource source ||
            Program.Editing || (autoMenu==null && Busy)){StopWatching();return;}
        var pixel=Forms.Cursor.Position;
        var here=View.PointFromScreen(new Point(pixel.X,pixel.Y));
        bool inside=new Rect(View.RenderSize).Contains(here) && WindowFromPoint(pixel)==source.Handle;
        if(DragBusy || ActiveActions!=null || Forms.Control.MouseButtons!=Forms.MouseButtons.None ||
            pinnedHover || (!inside && autoMenu!=null && OverPopup(autoMenu,WindowFromPoint(pixel))))
        {
            candidate=null;outsideSince=0;return;
        }
        ChangeHover(inside?ButtonUnderPointer(here):null,inside,Environment.TickCount64);
    }

    void ChangeHover(Button? next,bool inside,long now)
    {
        if(next==null)
        {
            candidate=null;
            if(autoMenu==null){StopWatching();return;}
            if(pinnedHover || l.Menu.LeaveMs==0){outsideSince=0;return;}
            if(outsideSince==0)outsideSince=now;
            if(now-outsideSince>=Math.Clamp(autoMenu.Items.OfType<MenuItem>().Any(i=>i.IsSubmenuOpen)?Math.Max(l.Menu.LeaveMs,l.Menu.GraceMs):l.Menu.LeaveMs,50,10000))StopWatching();
            return;
        }
        outsideSince=0;
        if(next==autoMenu?.PlacementTarget){candidate=null;return;}
        if(candidate!=next){candidate=next;candidateSince=now;return;}
        int delay=Math.Clamp(l.Menu.HoverMs,150,3000);
        if(now-candidateSince<(autoMenu==null?delay:Math.Clamp(l.Menu.SwitchMs,50,3000)))return;
        StopWatching();
        Safe(()=>{
            ContextMenu? menu=!CanHover(next)?null:next.Tag switch
            {
                DriveSpace drive when l.Menu.DriveMenu && l.Menu.DriveHover=>DriveMenu(drive),
                FolderGroup group =>Group(group),
                "places"=>Places(),
                "main"=>MainMenu(),
                FolderLink link when link.Browse=>Folder(link.Path),
                WindowsId =>WindowsMenu(),
                ToolsId =>ToolsMenu(),
                _=>null
            };
            if(menu==null){Mouse.Synchronize();return;}
            autoMenu=menu;
            menu.AddHandler(Mouse.PreviewMouseDownOutsideCapturedElementEvent,
                new MouseButtonEventHandler(OutsideHoverMenu),true);
            var pin=Add(menu,T("Przypnij menu","Pin menu"),()=>{});
            pin.StaysOpenOnClick=true;
            pin.IsCheckable=true;
            pin.Click+=(_,_)=>{pinnedHover=pin.IsChecked;outsideSince=0;
                pin.Header=pinnedHover?T("✓ Odepnij menu","✓ Unpin menu"):T("Przypnij menu","Pin menu");};
            menu.Items.Remove(pin);menu.Items.Insert(0,pin);
            menu.Closed+=(_,_)=>{if(autoMenu==menu)StopWatching();};
            Show(next,menu);
            if(menu.IsOpen)switchTimer.Start();
        });
    }
}

