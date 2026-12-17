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

public sealed class RAM : IWidget
{
    public string Name => UiText.Get("Pamięć RAM");
    public Field[] Fields => [new("pct", UiText.Get("Pokaż procent"), "True")];
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] uint[] memory);
    TextBlock text = new() { Margin = new Thickness(8, 0, 8, 0) };
    bool percent;
    public FrameworkElement Create(Context c) { percent = c.Options.Flag("pct", true); Tick(); return text; }
    public void Tick()
    {
        uint[] m = new uint[16]; m[0] = 64;
        if (!GlobalMemoryStatusEx(m)) return;
        double total = m[3] * 4.0 + m[2] / 1073741824d, free = m[5] * 4.0 + m[4] / 1073741824d;
        text.Text = percent ? $"RAM  {m[1]}%" : $"RAM  {total - free:0.0}/{total:0.0} GB";
    }
}

