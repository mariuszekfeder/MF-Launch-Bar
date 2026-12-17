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

public sealed class CPU : IWidget
{
    public string Name => UiText.Get("Procesor");
    public Field[] Fields => [new("chart", UiText.Get("Wykres"), "True")];
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    long prev, total;
    TextBlock text = new();
    System.Windows.Shapes.Polyline chart = new() { Width = 64, Height = 22, Stroke = Brushes.DeepSkyBlue, StrokeThickness = 1.6 };
    public FrameworkElement Create(Context c)
    {
        var box = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 7, 0) };
        text.VerticalAlignment = VerticalAlignment.Center; text.MinWidth = 76; box.Children.Add(text);
        if (c.Options.Flag("chart", true)) box.Children.Add(chart);
        Tick(); return box;
    }
    public void Tick()
    {
        if (!GetSystemTimes(out var idle, out var k, out var u)) return;
        double used = Math.Clamp(1 - (idle - prev) / (double)Math.Max(1, k + u - total), 0, 1);
        text.Text = total == 0 ? "CPU  …" : $"CPU  {used:P0}";
        prev = idle; total = k + u;
        if (chart.Points.Count == 32) chart.Points.RemoveAt(0);
        for (int i = 0; i < chart.Points.Count; i++) chart.Points[i] = new Point(i * 2, chart.Points[i].Y);
        chart.Points.Add(new Point(chart.Points.Count * 2, 21 - 20 * used));
    }
}

