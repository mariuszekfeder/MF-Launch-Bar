using System.Windows.Controls.Primitives;
static partial class Program
{
    static Profile? snapshot;
    internal static bool Editing=>snapshot!=null;
    internal static void BeginLayout()
    {
        if(Editing || editor!=null || !Access.Check())return;
        snapshot=Profile.Clone(Current);
        Strip.ClearClipboard();
        Rebuild(true);
    }
    internal static void EndLayout(bool apply)
    {
        if(snapshot==null)return;
        if(apply)Current.Save(FileName);
        else Current=snapshot;
        snapshot=null;
        Strip.ClearClipboard();
        Rebuild(true);
    }
    internal static void SaveLayout(){if(!Editing)Current.Save(FileName);}
}

sealed partial class Strip
{
    void EditCommands(ContextMenu menu)
    {
        if(Program.Editing)
        {
            Add(menu,T("Zapisz układ","Save layout"),()=>Program.EndLayout(true));
            Add(menu,T("Anuluj zmiany","Cancel changes"),()=>Program.EndLayout(false));
            return;
        }
        Add(menu,T("Edytuj pasek","Edit toolbar"),Program.BeginLayout).IsEnabled=!l.Menu.Locked;
        Add(menu,l.Menu.Locked?T("Odblokuj układ","Unlock layout"):T("Zablokuj układ","Lock layout"),()=>{
            if(!Access.Check())return;
            l.Menu.Locked=!l.Menu.Locked;Program.SaveLater();
        });
        menu.Items.Add(new Separator());
    }

    static (Strip Owner,StackPanel Cell,string Format)? moving;
    void LayoutDrop()
    {
        void Over(object sender,DragEventArgs e)
        {
            if(moving is not {} dragCell || !e.Data.GetDataPresent(dragCell.Format))return;
            e.Handled=true;
            e.Effects=Program.Editing && !l.Menu.Locked && !preview?DragDropEffects.Move:DragDropEffects.None;
        }
        View.PreviewDragEnter+=Over;View.PreviewDragOver+=Over;
        View.PreviewDrop+=(_,e)=>{
            if(moving is not {} d || !e.Data.GetDataPresent(d.Format))return;
            Over(View,e);
            if(e.Effects==DragDropEffects.None)return;
            var target=Cells().FirstOrDefault(c=>c.IsVisible && (l.Edge%2==0?e.GetPosition(c).Y<c.ActualHeight/2:e.GetPosition(c).X<c.ActualWidth/2));
            int slot=Row.Children.IndexOf(target??(UIElement)settings);
            if(d.Owner==this)Reorder(d.Cell,slot);
            else if(!TransferCell(d.Owner,(string)d.Cell.Tag,target?.Tag as string))e.Effects=DragDropEffects.None;
            Program.SaveLater();
        };
    }
    internal bool TransferCell(Strip other,string key,string? before)
    {
        if(other.l.Menu.Locked || l.Menu.Locked || other==this)return false;
        string id=key.Split(':')[0];
        if(id=="Grupy")
        {
            var g=other.b.Groups.FirstOrDefault(x=>"Grupy:"+x.BarId==key);
            if(g==null || b.Groups.Any(x=>x.BarId==g.BarId))return false;
            other.b.Groups.Remove(g);b.Groups.Add(g);
        }
        else if(id=="Skróty")
        {
            var p=other.b.Pins.FirstOrDefault(x=>"Skróty:"+x.BarId==key);
            if(p==null || b.Pins.Any(x=>x.BarId==p.BarId))return false;
            other.b.Pins.Remove(p);b.Pins.Add(p);
        }
        else
        {
            if(l.Opt(id).Enabled){Program.Notify(T("Element jest już na tym pasku.","Item already on this toolbar."));return false;}
            l.Modules[id]=Profile.Clone(other.l.Opt(id));
            if(id=="Dyski")b.Disks=Profile.Clone(other.b.Disks);
            if(id=="Zegar"){b.Clock=Profile.Clone(other.b.Clock);b.Seconds=other.b.Seconds;}
            if(id=="Miejsca"){l.PlacesIcon=other.l.PlacesIcon;l.PlacesFont=other.l.PlacesFont;l.PlacesLabel=other.l.PlacesLabel;l.PlacesName=other.l.PlacesName;}
            other.l.Opt(id).Enabled=false;
        }
        l.Opt(id).Enabled=true;
        if(other.l.Menu.Widths.Remove(key,out int w))l.Menu.Widths[key]=w;
        if(other.l.Menu.Gaps.Remove(key,out int gpx))l.Menu.Gaps[key]=gpx;
        other.l.ItemOrder.Remove(key);other.l.SideOrder.Remove(key);
        PlaceKey(key,before);
        return true;
    }
    void PlaceKey(string key,string? before)
    {
        var order=l.Edge%2==0?l.SideOrder:l.ItemOrder;
        var keys=Cells().Select(c=>(string)c.Tag).Where(k=>k!=key).ToList();
        int n=before==null?-1:keys.IndexOf(before);
        keys.Insert(n<0?keys.Count:n,key);
        var hidden=order.Except(keys).ToList();
        order.Clear();order.AddRange(keys);order.AddRange(hidden);
    }
    void EditCell(StackPanel cell,bool vertical)
    {
        string key=(string)cell.Tag;
        foreach(var old in cell.Children.OfType<FrameworkElement>().Where(x=>x.Uid=="edit26").ToList())cell.Children.Remove(old);
        double length=l.Menu.Widths.TryGetValue(key,out var w)?Math.Clamp(w,24,1600):double.NaN;
        cell.Width=vertical?double.NaN:length;cell.Height=vertical?length:double.NaN;
        var gap=Math.Clamp(l.Menu.Gaps.GetValueOrDefault(key),0,180);
        cell.Margin=vertical?new Thickness(0,gap,0,0):new Thickness(gap,0,0,0);
        if(!Program.Editing || l.Menu.Locked || preview)return;
        var grip=new Button{Uid="edit26",Content="⠿",FontSize=16,Foreground=Brushes.Aqua,Cursor=Cursors.SizeAll,Padding=new Thickness(2),
            ToolTip=T("Przeciągnij, aby przenieść. Kliknij, aby edytować.","Drag to move. Click to edit.")};
        var menu=Menu();
        void Change(Action change){change();Program.SaveLater();}
        void Resize(int delta)
        {
            var size=vertical?cell.ActualHeight:cell.ActualWidth;
            l.Menu.Widths[key]=Math.Clamp((int)size+delta,36,1600);
        }
        Add(menu,T("Zwiększ rozmiar","Increase size"),()=>Change(()=>Resize(12)));
        Add(menu,T("Zmniejsz rozmiar","Decrease size"),()=>Change(()=>Resize(-12)));
        Add(menu,T("Rozmiar automatyczny","Automatic size"),()=>Change(()=>l.Menu.Widths.Remove(key)));
        foreach(int delta in new[]{4,-4})
            Add(menu,delta>0?T("Odstęp +4 px","Gap +4 px"):T("Odstęp −4 px","Gap −4 px"),
                ()=>Change(()=>l.Menu.Gaps[key]=Math.Clamp(gap+delta,0,180)));
        Add(menu,T("Dodaj separator przed","Insert separator before"),()=>Change(()=>{
            var divider=new FolderLink("",""){Divider=true,VerticalLine=true};
            b.Pins.Add(divider);l.Opt("Skróty").Enabled=true;PlaceKey("Skróty:"+divider.BarId,key);
        }));
        void Remove()
        {
            if(!ConfirmAction(T("Usunąć element z paska? Pliki pozostaną na dysku.","Remove this item from the toolbar? Files will stay on disk.")))return;
            Change(()=>{
                if(key.StartsWith("Grupy:"))b.Groups.RemoveAll(x=>"Grupy:"+x.BarId==key);
                else if(key.StartsWith("Skróty:"))b.Pins.RemoveAll(x=>"Skróty:"+x.BarId==key);
                else l.Opt(key).Enabled=false;
                l.Menu.Gaps.Remove(key);l.Menu.Widths.Remove(key);
                l.ItemOrder.Remove(key);l.SideOrder.Remove(key);
            });
        }
        Add(menu,T("Usuń z paska…","Remove from toolbar…"),Remove);
        grip.ContextMenu=menu;grip.Click+=(_,_)=>Show(grip,menu);
        Point? start=null;
        grip.PreviewMouseLeftButtonDown+=(_,e)=>start=e.GetPosition(grip);
        grip.PreviewMouseMove+=(_,e)=>{
            if(start==null||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(grip)-start.Value).Length<6)return;
            start=null;e.Handled=true;grip.ReleaseMouseCapture();
            string format="MFLB.Layout."+Guid.NewGuid().ToString("N");
            moving=(this,cell,format);
            bool cancelled=false;
            void Query(object sender,QueryContinueDragEventArgs args){if(args.EscapePressed)cancelled=true;}
            grip.QueryContinueDrag+=Query;
            try
            {
                var effect=DragDrop.DoDragDrop(grip,new DataObject(format,format),DragDropEffects.Move);
                if(!cancelled && effect==DragDropEffects.None && Forms.Control.MouseButtons==Forms.MouseButtons.None &&
                    !Application.Current.Windows.OfType<BarWindow>().Any(x=>new Rect(x.RenderSize).Contains(x.PointFromScreen(new Point(Forms.Cursor.Position.X,Forms.Cursor.Position.Y)))))Remove();
            }
            finally{moving=null;grip.QueryContinueDrag-=Query;}
        };
        cell.Children.Insert(0,grip);
        var thumb=new Thumb{Uid="edit26",Background=Brushes.Turquoise,Opacity=.65,Cursor=vertical?Cursors.SizeNS:Cursors.SizeWE};
        if(vertical)thumb.Height=5;else thumb.Width=5;
        thumb.DragDelta+=(_,e)=>{
            Resize((int)(vertical?e.VerticalChange:e.HorizontalChange));
            if(vertical)cell.Height=l.Menu.Widths[key];else cell.Width=l.Menu.Widths[key];
        };
        cell.Children.Add(thumb);
    }
}
