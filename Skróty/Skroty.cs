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

public sealed class Skroty : IWidget
{
    public string Name => UiText.Get("Programy i skróty");
    public int Seconds => 60;
    public Field[] Fields => [new("compact", UiText.Get("Zmniejsz odstępy"), "False")];
    public FrameworkElement Create(Context c)
    {
        var host = c.Launcher!;
        var panel = new StackPanel { Orientation = host.Direction };
        foreach (var link in c.Bar.Pins)
        {
            var b = host.Shortcut(link);
            if (c.Options.Flag("compact")) b.Padding = new Thickness(2);
            panel.Children.Add(b);
        }
        if (panel.Children.Count == 0) panel.Visibility = Visibility.Collapsed;
        return panel;
    }
}

