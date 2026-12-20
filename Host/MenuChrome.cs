using System.Windows.Markup;
using System.Windows.Controls.Primitives;

sealed partial class Strip
{
    // Keep WPF's menu capture, keyboard navigation and native submenu timing.
    // The popup has its own visual tree and must carry the same frame as the root.
    static readonly DataTemplate Wrapping=(DataTemplate)XamlReader.Parse("""
    <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><AccessText Text="{Binding}" TextWrapping="Wrap" MaxWidth="320"/></DataTemplate>
    """);
    static readonly ControlTemplate ItemTemplate = (ControlTemplate)XamlReader.Parse("""
    <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="MenuItem">
      <Grid x:Name="Row" Background="{TemplateBinding Background}" SnapsToDevicePixels="True">
        <Grid.ColumnDefinitions>
          <ColumnDefinition Width="Auto"/><ColumnDefinition/><ColumnDefinition Width="Auto"/>
        </Grid.ColumnDefinitions>
        <ContentPresenter ContentSource="Icon" VerticalAlignment="Center" Margin="2,0,5,0"/>
        <ContentPresenter Grid.Column="1" ContentSource="Header" RecognizesAccessKey="True"
            VerticalAlignment="Center" Margin="0,0,3,0" MaxWidth="440" TextOptions.TextFormattingMode="Display"/>
        <Border Grid.Column="2" x:Name="Arrow" CornerRadius="10" Height="18" Width="18"
            Visibility="Collapsed" HorizontalAlignment="Center" VerticalAlignment="Center">
           <Path Data="M 0 0 L 4 4 L 0 8" Stroke="{TemplateBinding Foreground}" HorizontalAlignment="Center" VerticalAlignment="Center"/>
        </Border>
        <Popup x:Name="PART_Popup" AllowsTransparency="True" Placement="Right"
            PlacementTarget="{Binding ElementName=Row}" VerticalOffset="0" HorizontalOffset="-2"
            IsOpen="{Binding IsSubmenuOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}" Focusable="False">
          <Grid MinWidth="205" MaxHeight="660" Background="Transparent" SnapsToDevicePixels="True">
            <ContentPresenter Content="{TemplateBinding Tag}"/>
            <DockPanel Margin="{TemplateBinding Padding}">
              <Border x:Name="PreviewSlot" DockPanel.Dock="Top" HorizontalAlignment="Center" IsHitTestVisible="False"
                      Width="212" Height="128" Margin="0,0,0,8" Visibility="Collapsed"/>
              <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled">
              <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Cycle" KeyboardNavigation.TabNavigation="Cycle"/>
              </ScrollViewer>
            </DockPanel>
          </Grid>
        </Popup>
      </Grid>
      <ControlTemplate.Triggers>
        <Trigger Property="HasItems" Value="True"><Setter TargetName="Arrow" Property="Visibility" Value="Visible"/></Trigger>
        <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Row" Property="Background" Value="{DynamicResource MF.Highlight}"/></Trigger>
        <Trigger Property="IsSubmenuOpen" Value="True"><Setter TargetName="Arrow" Property="Background" Value="#455F759A"/></Trigger>
        <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Row" Property="Opacity" Value=".6"/></Trigger>
      </ControlTemplate.Triggers>
    </ControlTemplate>
    """);

    BarSkin? MenuSkin => l.ActiveMenuSkin();
    int Side(string? title) => !l.MenuCaptions || string.IsNullOrEmpty(title) ? 0 : MenuSkin?.Caption != null ? 42 : 32;

    internal Thickness MenuInsets(string? title)
    {
        var a = MenuSkin?.Menu is { Length: > 0 } ? MenuSkin.MenuPadding ?? MenuSkin.MenuEdges : null;
        int Pad(int i) => a is { Length: 4 } ? Math.Clamp(a[i], 3, 80) : 9;
        return new Thickness(Side(title) + Pad(0), Pad(2), Pad(1), Pad(3));
    }

    static ImageSource StateImage(byte[] bytes, int count, int index)
    {
        var bmp = Decode(bytes);
        if (bmp.PixelHeight % count != 0) return bmp;
        int height = bmp.PixelHeight / count;
        return new CroppedBitmap(bmp, new Int32Rect(0, index * height, bmp.PixelWidth, height));
    }

    internal Grid MenuFrame(string? title, Action? close = null)
    {
        var skin = MenuSkin;
        int side = Side(title);
        var root = new Grid { Background = Brushes.Transparent };
        var body = Frame(l, true);
        body.Opacity = 1-Math.Clamp(l.Menu.Transparency,0,100)/100d;
        bool hasRail = skin?.Caption != null;
        body.Margin = new Thickness(hasRail ? side : 0, 0, 0, 0);
        root.Children.Add(body);
        if (side > 0)
        {
            var rail = new Grid { Width = side + 4, HorizontalAlignment = HorizontalAlignment.Left, ClipToBounds = true };
            if (skin?.Caption != null)
                rail.Children.Add(new Nine(Decode(skin.Caption), skin.CaptionEdges));
            else
            {
                var accent = Paint(MenuInk(l));
                accent.Opacity = .28;
                rail.Margin = new Thickness(5, MenuInsets(title).Top, 0, MenuInsets(title).Bottom);
                rail.Width = side;
                rail.Children.Add(new Border { BorderBrush = accent, BorderThickness = new Thickness(0, 0, 1, 0) });
            }
            var caption = new TextBlock
            {
                Text = title,
                FontFamily = new FontFamily(l.CaptionFont),
                FontSize = Math.Clamp(l.CaptionPoints, 7, 28) * 4 / 3,
                FontWeight = FontWeights.Bold,
                Foreground = Paint(l.Ink ?? skin?.CaptionColor ?? MenuInk(l)),
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, skin?.Caption == null ? 8 : 42, 4, 17),
                TextTrimming = TextTrimming.CharacterEllipsis,
                LayoutTransform = new RotateTransform(-90),
                MaxWidth = 350
            };
            rail.Children.Add(caption);
            root.Children.Add(rail);
        }

        if (close != null && skin?.CloseIcon is byte[] data && MenuInsets(title).Top >= 20)
        {
            var image = new Image
            {
                Width = 15,
                Height = 15,
                Source = StateImage(data, 3, 0),
                ToolTip = UiText.Get("Zamknij menu"),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 3, 14, 0)
            };
            image.MouseEnter += (_, _) => image.Source = StateImage(data, 3, 1);
            image.MouseLeave += (_, _) => image.Source = StateImage(data, 3, 0);
            image.PreviewMouseLeftButtonDown += (_, e) => { e.Handled = true; close(); };
            body.Children.Add(image);
        }
        return root;
    }

    void StyleSubmenu(MenuItem i, string title)
    {
        i.Padding = MenuInsets(title);
        i.Tag = MenuFrame(title, () => i.IsSubmenuOpen = false);
        if (MenuSkin?.Arrow is not byte[] data) return;
        var normal = StateImage(data, 3, 0);
        var active = StateImage(data, 3, 1);
        i.Loaded += (_, _) =>
        {
            if (i.Template.FindName("Arrow", i) is Border arrow)
            {
                var img = new Image { Source = normal, Width = 17, Height = 17 };
                arrow.Child = img;
                i.MouseEnter += (_, _) => img.Source = active;
                i.MouseLeave += (_, _) => img.Source = normal;
            }
        };
    }
}



