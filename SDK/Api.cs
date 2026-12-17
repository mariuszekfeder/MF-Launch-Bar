global using System;
global using System.IO;
global using System.Linq;
global using System.Collections.Generic;
global using System.Drawing;
using System.Windows;
using System.Windows.Controls;

public sealed class Options
{
    public bool Enabled { get; set; }
    public int Interval { get; set; }
    public string? Skin { get; set; }
    public Dictionary<string, string> Values { get; set; } = new();
    public string Get(string key, string fallback = "") => Values.GetValueOrDefault(key, fallback);
    public bool Flag(string key, bool fallback = false) => Get(key, fallback.ToString()) == "True";
    public int Num(string key, int fallback) => int.TryParse(Get(key), out int n) ? n : fallback;
}

public record Field(string Key, string Label, string Default = "", int Min = 0, int Max = 0);
public interface IWidget
{
    string Name { get; }
    int Seconds => 1;
    Field[] Fields => [];
    FrameworkElement Create(Context c);
    void Tick() { }
    void Stop() { }
}

public sealed record Launcher(Orientation Direction, Func<FolderGroup, Button> Group, Func<FolderLink, Button> Shortcut);
public sealed record Context(Settings Bar, Options Options, bool Preview, Action<string> Open, Action<string> Notify, Launcher? Launcher = null)
{
    public Button Button(string label, Action click)
    {
        var b = new Button { Content = label };
        b.Click += (_, _) => click();
        return b;
    }
    public void Confirm(string question, Action run)
    {
        if (!Preview && MessageBox.Show(question, "MF Launch Bar", MessageBoxButton.YesNo,
            MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes) run();
    }
}

