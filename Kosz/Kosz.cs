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

public sealed class Kosz : IWidget
{
    public string Name => UiText.Get("Kosz");
    public int Seconds => 15;
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBin(string? path, [In, Out] int[] info);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBin(nint owner, string? path, uint flags);
    Button b = null!;
    public FrameworkElement Create(Context c)
    {
        b = c.Button(UiText.Get("Kosz"), () => c.Open("shell:RecycleBinFolder"));
        var item = new MenuItem { Header = UiText.Get("Opróżnij kosz…") };
        item.Click += (_, _) => c.Confirm(UiText.Get("Trwale usunąć wszystkie elementy z kosza?"), () => { SHEmptyRecycleBin(0, null, 0); Tick(); });
        b.ContextMenu = new ContextMenu(); b.ContextMenu.Items.Add(item); Tick(); return b;
    }
    public void Tick()
    {
        int[] info = new int[6]; info[0] = 20;
        if (SHQueryRecycleBin(null, info) == 0) b.Content = UiText.Get("Kosz  ") + info[3];
    }
}

