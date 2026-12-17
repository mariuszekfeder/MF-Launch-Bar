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

public sealed class Dzwiek : IWidget
{
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);
    static void Press(byte key) { keybd_event(key, 0, 0, 0); keybd_event(key, 0, 2, 0); }
    public string Name => UiText.Get("Głośność");
    public Field[] Fields => [new("step", UiText.Get("Liczba kroków"), "1", 1, 10)];
    public FrameworkElement Create(Context c)
    {
        void Change(byte key) { for (int i = 0; i < Math.Clamp(c.Options.Num("step", 1), 1, 10); i++) Press(key); }
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(c.Button("−", () => Change(174))); p.Children.Add(c.Button("🔊", () => Press(173)));
        p.Children.Add(c.Button("+", () => Change(175)));
        p.MouseWheel += (_, e) => Change((byte)(e.Delta > 0 ? 175 : 174)); return p;
    }
}

