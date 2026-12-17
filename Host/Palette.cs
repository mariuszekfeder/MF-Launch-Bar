using System.Windows.Shapes;
using System.Globalization;
using System.Windows.Controls.Primitives;

// Odcień 0–360, nasycenie i jasność 0–1.
sealed class Palette : Grid
{
    readonly Border field = new() { CornerRadius = new CornerRadius(5) };
    readonly Canvas pointer = new() { IsHitTestVisible = false };
    readonly Ellipse marker = new() { Width = 14, Height = 14, Stroke = Brushes.White, StrokeThickness = 2, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 3, ShadowDepth = 0, Opacity = .9 } };
    readonly Slider hue = new() { Minimum = 0, Maximum = 360, IsMoveToPointEnabled = true };
    readonly Border swatch = new() { Height = 45, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), BorderBrush = Paint(0xD4DDE4) };
    internal readonly TextBox Hex = Box(7);
    internal readonly TextBox[] RGB = [Box(3), Box(3), Box(3)];
    readonly Action<int> changed;
    double h, s, v;
    bool updating;
    int last;
    static TextBox Box(int length) => new() { MaxLength = length, Padding = new Thickness(4), TextAlignment = TextAlignment.Center, BorderBrush = Paint(0xCAD7E2), FontFamily = new FontFamily("Consolas") };
    public Palette(int color, Action<int> onColor)
    {
        changed = onColor;
        Margin = new Thickness(0, 4, 0, 9);
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(187) });
        var left = new DockPanel();
        Children.Add(left);
        var bar = new Grid { Height = 25, Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(bar, Dock.Bottom); left.Children.Add(bar);
        var spectrum = new LinearGradientBrush { StartPoint = new Point(0, .5), EndPoint = new Point(1, .5) };
        for (int i = 0; i <= 6; i++) spectrum.GradientStops.Add(new GradientStop(Paint(ConvertHSV(i * 60, 1, 1)).Color, i / 6d));
        bar.Children.Add(new Border { Background = spectrum, CornerRadius = new CornerRadius(5), Height = 15, Margin = new Thickness(6, 0, 6, 0) });
        hue.Template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Slider">
          <Grid Background="Transparent">
            <Track x:Name="PART_Track">
              <Track.Thumb><Thumb Width="14" Cursor="Hand"><Thumb.Template><ControlTemplate TargetType="Thumb">
                <Border BorderBrush="#5A626A" BorderThickness="1" CornerRadius="5">
                  <Border BorderBrush="White" Background="Transparent" BorderThickness="3" CornerRadius="4"/>
                </Border>
              </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
            </Track>
          </Grid>
        </ControlTemplate>
        """);
        bar.Children.Add(hue);
        hue.ValueChanged += (_, _) => { if (!updating) { h = hue.Value; Refresh(true); } };
        var area = new Grid { MinHeight = 134, Cursor = Cursors.Cross, ClipToBounds = true };
        left.Children.Add(area);
        area.Children.Add(field);
        area.Children.Add(new Border { CornerRadius = new CornerRadius(5), Background = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0) });
        area.Children.Add(new Border { CornerRadius = new CornerRadius(5), Background = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90) });
        pointer.Children.Add(marker); area.Children.Add(pointer);
        area.SizeChanged += (_, _) => Position();
        void Pick(MouseEventArgs e)
        {
            var point = e.GetPosition(area);
            s = Math.Clamp(point.X / Math.Max(1, area.ActualWidth), 0, 1);
            v = 1 - Math.Clamp(point.Y / Math.Max(1, area.ActualHeight), 0, 1);
            Refresh(true);
        }
        area.MouseLeftButtonDown += (_, e) => { area.CaptureMouse(); Pick(e); };
        area.MouseMove += (_, e) => { if (area.IsMouseCaptured) Pick(e); };
        area.MouseLeftButtonUp += (_, e) => { area.ReleaseMouseCapture(); Pick(e); };
        var right = new StackPanel { Margin = new Thickness(18, 0, 0, 0) };
        SetColumn(right, 1); Children.Add(right); right.Children.Add(swatch);
        right.Children.Add(new TextBlock { Text = "HEX", FontSize = 12, Margin = new Thickness(0, 5, 0, 2) });
        right.Children.Add(Hex);
        var rgb = new UniformGrid { Rows = 1, Columns = 3 }; right.Children.Add(rgb);
        for (int i = 0; i < 3; i++)
        {
            var stack = new StackPanel { Margin = new Thickness(i == 0 ? 0 : 4, 6, 0, 0) };
            stack.Children.Add(new TextBlock { Text = "RGB"[i].ToString(), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center });
            stack.Children.Add(RGB[i]); rgb.Children.Add(stack);
            RGB[i].TextChanged += (_, _) =>
            {
                if (updating || RGB.Any(b => !byte.TryParse(b.Text, out _))) return;
                Set((byte.Parse(RGB[0].Text) << 16) | (byte.Parse(RGB[1].Text) << 8) | byte.Parse(RGB[2].Text), true, true);
            };
        }
        Hex.TextChanged += (_, _) =>
        {
            string val = Hex.Text.TrimStart('#');
            if (!updating && val.Length == 6 && int.TryParse(val, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int n)) Set(n, true, true);
        };
        foreach (var box in RGB.Append(Hex)) box.LostKeyboardFocus += (_, _) => Refresh(false);
        Set(color);
    }
    void Position()
    {
        Canvas.SetLeft(marker, s * Math.Max(0, field.ActualWidth - 2) - 6);
        Canvas.SetTop(marker, (1 - v) * Math.Max(0, field.ActualHeight - 2) - 6);
    }
    internal static int ConvertHSV(double hue, double saturation, double value)
    {
        double k = hue % 360 / 60, c = value * saturation, x = c * (1 - Math.Abs(k % 2 - 1)), m = value - c;
        var (r, g, b) = k switch { < 1 => (c, x, 0d), < 2 => (x, c, 0d), < 3 => (0d, c, x), < 4 => (0d, x, c), < 5 => (x, 0d, c), _ => (c, 0d, x) };
        int Channel(double n) => (int)Math.Round((n + m) * 255);
        return (Channel(r) << 16) | (Channel(g) << 8) | Channel(b);
    }
    public void Set(int rgb, bool notify = false, bool preserve = false)
    {
        var color = System.Drawing.Color.FromArgb(rgb);
        double max = Math.Max(color.R, Math.Max(color.G, color.B)), min = Math.Min(color.R, Math.Min(color.G, color.B));
        if (max != min) h = color.GetHue();
        s = max == 0 ? 0 : 1 - min / max; v = max / 255;
        Refresh(notify, preserve);
    }
    void Refresh(bool notify, bool preserve = false)
    {
        updating = true;
        hue.Value = h; field.Background = Paint(ConvertHSV(h, 1, 1)); Position();
        int rgb = ConvertHSV(h, s, v);
        swatch.Background = Paint(rgb);
        if (!preserve || !Hex.IsKeyboardFocused) Hex.Text = $"#{rgb:X6}";
        for (int i = 0; i < 3; i++) if (!preserve || !RGB[i].IsKeyboardFocused) RGB[i].Text = ((rgb >> (16 - 8 * i)) & 255).ToString();
        updating = false;
        if (notify && last != rgb) changed(rgb);
        last = rgb;
    }
}
