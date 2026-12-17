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

public sealed class Zegar : IWidget
{
    public string Name => UiText.Get("Zegar");
    public Field[] Fields => [new("alarm", UiText.Get("Alarm lokalny (HH:mm)")), new("message", UiText.Get("Treść alarmu"), UiText.Get("Pora na przerwę"))];
    Context c = null!;
    TextBlock text = null!;
    string last = "";
    public FrameworkElement Create(Context context)
    {
        c = context;
        var o = c.Bar.Clock;
        text = new TextBlock
        {
            FontFamily = new FontFamily(o.FontName),
            FontSize = Math.Clamp(o.Points, 6, 80) * 4 / 3,
            FontWeight = o.Style.HasFlag(System.Drawing.FontStyle.Bold) ? FontWeights.Bold : FontWeights.Normal,
            FontStyle = o.Style.HasFlag(System.Drawing.FontStyle.Italic) ? FontStyles.Italic : FontStyles.Normal,
            TextAlignment = o.Center ? TextAlignment.Center : TextAlignment.Left,
            Foreground = new SolidColorBrush(Color.FromRgb((byte)(c.Bar.Accent >> 16), (byte)(c.Bar.Accent >> 8), (byte)c.Bar.Accent))
        };
        Tick();
        var sample = new TextBlock { FontFamily = text.FontFamily, FontWeight = text.FontWeight, FontSize = text.FontSize, FontStyle = text.FontStyle };
        for (int i = 0; i < 10; i++)
        {
            sample.Text = new string(text.Text.Select(ch => char.IsDigit(ch) ? (char)('0' + i) : ch).ToArray());
            sample.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            text.MinWidth = Math.Max(text.MinWidth, Math.Ceiling(sample.DesiredSize.Width) + 2);
        }
        var b = c.Button("", () => c.Open("ms-settings:dateandtime")); b.Content = text; return b;
    }
    public void Tick()
    {
        text.Text = c.Bar.Clock.Display(c.Bar.Seconds);
        var now = DateTime.Now;
        if (!c.Preview && now.ToString("HH:mm") == c.Options.Get("alarm") && last != now.ToString("g"))
        {
            last = now.ToString("g"); System.Media.SystemSounds.Exclamation.Play(); c.Notify(c.Options.Get("message", "Alarm"));
        }
    }
}

