using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Runtime.InteropServices;
using System.Diagnostics;

public sealed class Grupy : IWidget
{
    public string Name => UiText.Get("Foldery i grupy");
    public int Seconds => 60;
    public Field[] Fields => [new("arrow", UiText.Get("Strzałka przy podpisie"), "True")];
    public FrameworkElement Create(Context c)
    {
        var host = c.Launcher!;
        var panel = new StackPanel { Orientation = host.Direction };
        foreach (var group in c.Bar.Groups)
        {
            var b = host.Group(group);
            if (group.ShowName && c.Options.Flag("arrow", true) && b.Content is StackPanel row)
                row.Children.Add(new TextBlock { Text = "  ▾", VerticalAlignment = VerticalAlignment.Center });
            panel.Children.Add(b);
        }
        if (panel.Children.Count == 0) panel.Visibility = Visibility.Collapsed;
        return panel;
    }
}

