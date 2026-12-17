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

public sealed class Muzyka : IWidget
{
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);
    static void Press(byte key) { keybd_event(key, 0, 0, 0); keybd_event(key, 0, 2, 0); }
    public string Name => UiText.Get("Odtwarzacz");
    public Field[] Fields => [new("aimp", UiText.Get("Pokaż tytuł z AIMP"), "True")];
    readonly TextBlock title = new() { Width = 190, TextWrapping = TextWrapping.NoWrap, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    public FrameworkElement Create(Context c)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal };
        p.Children.Add(c.Button("⏮", () => Press(177))); p.Children.Add(c.Button("▶ Ⅱ", () => Press(179)));
        p.Children.Add(c.Button("⏭", () => Press(176)));
        if (c.Options.Flag("aimp", true))
        {
            // Isolate title changes from the strip and its neighbouring native NST window.
            var viewport = new Grid { Width = 190, Height = 26, ClipToBounds = true };
            viewport.Children.Add(title);
            p.Children.Add(viewport);
            Tick();
        }
        return p;
    }
    public void Tick()
    {
        if (title.Parent == null) return;
        var players = Process.GetProcessesByName("AIMP");
        string caption = "";
        foreach (var player in players)
        {
            using (player)
            {
                if (caption.Length != 0) continue;
                try { caption = player.MainWindowTitle.Trim(); }
                catch (InvalidOperationException) { } // AIMP exited during the poll.
            }
        }
        if (players.Length > 0 && caption.Length == 0) return;
        if (title.Text == caption) return;
        title.Text = caption;
        title.ToolTip = caption.Length == 0 ? null : caption;
    }
}
