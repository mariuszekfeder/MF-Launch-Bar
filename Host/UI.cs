using System.Windows.Markup;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Effects;

static class UI
{
    public static SolidColorBrush Paint(int rgb) => new(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
    public static readonly int[] Surfaces = [0x101D2D, 0x202126, 0x0C2926, 0xF0F4FA, 0x322449];
    public static int Ink(Layout l) => l.Ink ?? (l.Bar.SkinBar ? l.Skin(l.Bar.ActiveSkin)?.TextColor : null) ?? (l.Bar.Theme == 3 ? 0x142C46 : 0xF2F7FC);
    public static BitmapSource Decode(byte[] data)
    {
        using var s = new MemoryStream(data);
        var b = BitmapFrame.Create(s, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
        b.Freeze(); return b;
    }
    public static byte[] ImportIcon(string path)
    {
        if (new FileInfo(path).Length > 16000000) throw new IOException(UiText.Get("Limit ikony to 16 MB."));
        using var stream = File.OpenRead(path);
        var image = BitmapDecoder.Create(stream, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad).Frames.MaxBy(x => x.PixelWidth)!;
        if ((long)image.PixelWidth * image.PixelHeight > 16000000) throw new IOException(UiText.Get("Za duża ikona."));
        double scale = Math.Min(1, 256d / Math.Max(image.PixelWidth, image.PixelHeight));
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(new TransformedBitmap(image, new ScaleTransform(scale, scale))));
        using var output = new MemoryStream(); png.Save(output); return output.ToArray();
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern nint SHGetFileInfo(string path, uint attr, out Shell info, uint size, uint flags);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Shell { public nint icon; public int index; public uint attrs; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string type; }
    [DllImport("user32.dll")] static extern bool DestroyIcon(nint icon);
    [DllImport("comctl32.dll")] static extern nint ImageList_GetIcon(nint list, int index, uint flags);
    public static Image Icon(string path, bool folder, double size, byte[]? png = null, bool arrows = false)
    {
        ImageSource? src = null;
        if (png != null) src = Decode(png);
        else
        {
            nint handle = 0;
            uint length = (uint)Marshal.SizeOf<Shell>();
            if (!arrows && !folder && Path.GetExtension(path).ToLowerInvariant() is ".lnk" or ".url" or ".appref-ms")
            {
                // Retrieve the base image without the Windows shortcut overlay.
                const uint SystemIconIndex = 0x4000;
                var list = SHGetFileInfo(path, 0, out var item, length, SystemIconIndex);
                if (list != 0) handle = ImageList_GetIcon(list, item.index, 1);
            }
            if (handle == 0 && SHGetFileInfo(folder ? "Folder" : path, folder ? 16u : 0u,
                out var sh, length, folder ? 0x110u : 0x100u) != 0) handle = sh.icon;
            if (handle != 0)
            {
                try { src = Imaging.CreateBitmapSourceFromHIcon(handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); }
                finally { DestroyIcon(handle); }
            }
        }
        var image = new Image { Source = src, Height = size, Width = size, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality); return image;
    }
    public static void Safe(Action a)
    {
        try { a(); } catch (Exception ex) { Program.Log(ex); if (Program.Testing) throw; MessageBox.Show(ex.Message, "MF Launch Bar"); }
    }
    public static void Open(string file, string? args = null) => Safe(() => Process.Start(new ProcessStartInfo(file, args ?? "") { UseShellExecute = true }));
    public static Button Btn(string name, Action click)
    {
        var b = new Button { Content = name, Padding = new Thickness(10, 6, 10, 6), Margin = new Thickness(0, 0, 6, 5), MinHeight = 30 };
        b.Click += (_, _) => Safe(click); return b;
    }
    public static readonly Style BarButton = (Style)XamlReader.Parse("""
    <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
      <Setter Property="Background" Value="Transparent"/>
      <Setter Property="Padding" Value="7,3"/>
      <Setter Property="HorizontalContentAlignment" Value="Stretch"/>
      <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Button">
        <Border x:Name="box" Background="{TemplateBinding Background}" CornerRadius="7" Padding="{TemplateBinding Padding}">
          <ContentPresenter VerticalAlignment="Center" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}"/>
        </Border>
        <ControlTemplate.Triggers>
          <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="box" Property="Background" Value="#38A8CEE0"/></Trigger>
          <Trigger Property="IsPressed" Value="True"><Setter TargetName="box" Property="Background" Value="#5590C6E0"/></Trigger>
        </ControlTemplate.Triggers>
      </ControlTemplate></Setter.Value></Setter>
    </Style>
    """);
    public static int MenuInk(Layout l) => l.Ink ?? l.ActiveMenuSkin()?.MenuText ?? Ink(l);

    public static Grid Frame(Layout l, bool menu = false, string? module = null)
    {
        var b = l.Bar;
        var s = menu ? l.ActiveMenuSkin() : l.Skin(module ?? b.ActiveSkin);
        bool bottom = l.Edge == 3 && s?.Bottom != null;
        bool dedicatedMenu = menu && s?.Menu is { Length: > 0 };
        var data = dedicatedMenu ? s?.Menu : (b.SkinBar || module != null) ? (bottom ? s?.Bottom : s?.Top) : null;
        var edges = dedicatedMenu ? s?.MenuEdges : bottom ? s?.BottomEdges ?? s?.TopEdges : s?.TopEdges;
        var root = new Grid { Background = Brushes.Transparent };
        int bg = l.Background ?? Surfaces[Math.Clamp(b.Theme, 0, Surfaces.Length - 1)];
        var baseColor = Paint(bg);
        FrameworkElement surface = data is { Length: > 0 } ? new Nine(Decode(data), edges, dedicatedMenu && s?.TileMenu == true) :
            new Border
            {
                Background = l.Glass ? new LinearGradientBrush(Color.Add(baseColor.Color, Color.FromArgb(0, 12, 16, 20)), baseColor.Color, 90) : baseColor,
                CornerRadius = new CornerRadius(Math.Clamp(b.Radius, 0, menu ? 26 : 90)),
                BorderThickness = new Thickness(l.Glass ? 1 : 0),
                BorderBrush = new SolidColorBrush(Color.FromArgb(53, 220, 239, 255))
            };
        surface.Opacity = menu ? 1 : Math.Clamp(b.OpacityPercent / 100d, 0, 1);
        surface.IsHitTestVisible = false;
        if (l.Shadow && !menu) surface.Effect = new DropShadowEffect { BlurRadius = 6, ShadowDepth = 1, Opacity = .35 };
        root.Children.Add(surface);
        var ink = Paint(menu ? MenuInk(l) : module == null ? Ink(l) : s?.TextColor ?? Ink(l));
        // A standalone PNG can contain lettering. Preserve its alpha outside the artwork.
        if (menu && !dedicatedMenu && edges == null && data is { Length: > 0 })
        {
            var c = ink.Color;
            var tint = c.R * 0.299 + c.G * 0.587 + c.B * 0.114 > 145 ? Brushes.Black : Brushes.White;
            root.Children.Add(new Border
            {
                IsHitTestVisible = false,
                Opacity = .72,
                Background = tint,
                OpacityMask = new ImageBrush(Decode(data)) { Stretch = Stretch.Fill }
            });
        }
        TextBlock.SetForeground(root, ink);
        var style = new Style(typeof(Button), BarButton); style.Setters.Add(new Setter(Control.ForegroundProperty, ink));
        root.Resources[typeof(Button)] = style;
        return root;
    }
    public static Thickness Insets(Layout l)
    {
        var skin = l.Bar.SkinBar ? l.Skin(l.Bar.ActiveSkin) : null;
        var edges = l.Edge == 3 ? skin?.BottomEdges ?? skin?.TopEdges : skin?.TopEdges;
        return edges is { Length: 4 } ? new Thickness(Math.Clamp(edges[0] / 2, 10, 64), 6, Math.Clamp(edges[1] / 2, 10, 64), 6) : new Thickness(13, 6, 13, 6);
    }
}
sealed class Nine(BitmapSource source, int[]? margins, bool tileMiddle = false) : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        if (margins is not { Length: 4 }) { dc.DrawImage(source, new Rect(0, 0, w, h)); return; }
        static (int[] src, double[] dst) Axis(int size, double target, int a, int b)
        {
            a = Math.Clamp(a, 0, size - 1); b = Math.Clamp(b, 0, size - a - 1);
            double f = Math.Min(1, target / Math.Max(1, a + b));
            return ([0, a, size - b, size], [0, Math.Round(a * f), target - Math.Round(b * f), target]);
        }
        var x = Axis(source.PixelWidth, w, margins[0], margins[1]);
        var y = Axis(source.PixelHeight, h, margins[2], margins[3]);
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
        {
            int sw = x.src[i + 1] - x.src[i], sh = y.src[j + 1] - y.src[j];
            double dw = x.dst[i + 1] - x.dst[i], dh = y.dst[j + 1] - y.dst[j];
            if (sw <= 0 || sh <= 0 || dw <= 0 || dh <= 0) continue;
            var image = new CroppedBitmap(source, new Int32Rect(x.src[i], y.src[j], sw, sh));
            var rect = new Rect(x.dst[i], y.dst[j], dw, dh);
            if (tileMiddle && j == 1)
            {
                dc.PushClip(new RectangleGeometry(rect));
                for (double offset = 0; offset < dh; offset += sh)
                    dc.DrawImage(image, new Rect(rect.X, rect.Y + offset, dw, sh));
                dc.Pop();
            }
            else dc.DrawImage(image, rect);
        }
    }
}






