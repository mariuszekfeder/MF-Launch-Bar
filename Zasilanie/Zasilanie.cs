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

public sealed class Zasilanie : IWidget
{
    public string Name => UiText.Get("Zasilanie");
    public FrameworkElement Create(Context c)
    {
        var menu = new ContextMenu();
        void Add(string name, Action act)
        {
            var i = new MenuItem { Header = name + "…" }; i.Click += (_, _) => c.Confirm(name + " komputer?", act); menu.Items.Add(i);
        }
        void Run(string mode) => Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), mode + " /t 0") { CreateNoWindow = true });
        Add(UiText.Get("Wyłącz"), () => Run("/s")); Add(UiText.Get("Uruchom ponownie"), () => Run("/r"));
        Add(UiText.Get("Uśpij"), () => System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false));
        var b = c.Button("⏻", () => menu.IsOpen = true); menu.PlacementTarget = b; b.ContextMenu = menu; return b;
    }
}


