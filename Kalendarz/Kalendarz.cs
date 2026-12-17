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

public sealed class Kalendarz : IWidget
{
    public string Name => "Kalendarz";
    public Field[] Fields => [new("day", "Data przypomnienia (dd.MM.rrrr)"), new("memo", "Treść przypomnienia")];
    Button b = null!; Context c = null!; string last = "";
    public FrameworkElement Create(Context ctx)
    {
        c = ctx; b = c.Button("", () =>
        {
            var w = new Window
            {
                Title = "Kalendarz",
                Topmost = true,
                SizeToContent = SizeToContent.WidthAndHeight,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = new Calendar { SelectedDate = DateTime.Today, LayoutTransform = new ScaleTransform(1.6, 1.6) }
            };
            w.Show();
        });
        Tick(); return b;
    }
    public void Tick()
    {
        string date = DateTime.Today.ToString("dd.MM.yyyy"); b.Content = DateTime.Today.ToString("ddd, d MMM");
        if (!c.Preview && last != date && c.Options.Get("day") == date) { last = date; c.Notify(c.Options.Get("memo")); }
    }
}

