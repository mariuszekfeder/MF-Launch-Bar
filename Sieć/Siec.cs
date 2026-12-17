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

public sealed class Siec : IWidget
{
    public string Name => UiText.Get("Sieć");
    public Field[] Fields => [new("adapter", UiText.Get("Nazwa karty (puste = wszystkie)")), new("bits", UiText.Get("W megabitach/s"), "False")];
    TextBlock text = new() { MinWidth = 126, Margin = new Thickness(8, 0, 8, 0) };
    Options o = null!;
    long down, up, time;
    public FrameworkElement Create(Context c) { o = c.Options; Tick(); return text; }
    public void Tick()
    {
        long d = 0, u = 0;
        foreach (var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up ||
                nic.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Loopback ||
                !nic.Name.Contains(o.Get("adapter"), StringComparison.OrdinalIgnoreCase)) continue;
            var stat = nic.GetIPStatistics(); d += stat.BytesReceived; u += stat.BytesSent;
        }
        long now = Environment.TickCount64;
        double k = (o.Flag("bits") ? 8d : 1d) / 1000 / Math.Max(1, now - time);
        text.Text = time == 0 ? UiText.Get("Sieć  …") : $"↓ {Math.Max(0, d - down) * k:0.00}   ↑ {Math.Max(0, u - up) * k:0.00} " + (o.Flag("bits") ? "Mb/s" : "MB/s");
        time = now; down = d; up = u;
    }
}

