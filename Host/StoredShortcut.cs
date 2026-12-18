using System.Security.Cryptography;

internal static class StoredShortcut
{
    internal static string Keep(string path)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetExtension(path).ToLowerInvariant() is not (".lnk" or ".url" or ".appref-ms")
            || Directory.Exists(path)) return path;
        string root = Path.Combine(Program.Home, "Ustawienia", "Skróty");
        if (Path.GetFullPath(path).StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return path;

        using var source = File.OpenRead(path);
        string hash = Convert.ToHexString(SHA256.HashData(source));
        string folder = Path.Combine(root, hash);
        string copy = Path.Combine(folder, Path.GetFileName(path));
        if (File.Exists(copy))
        {
            using var existing = File.OpenRead(copy);
            if (Convert.ToHexString(SHA256.HashData(existing)) == hash) return copy;
        }
        Directory.CreateDirectory(folder);
        string temp = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            File.Copy(path, temp);
            File.Move(temp, copy, true);
        }
        finally { File.Delete(temp); }
        return copy;
    }

    internal static bool MigrateDesktop(Profile profile)
    {
        var desktops = new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }
            .Select(f => Environment.GetFolderPath(f)).Where(p => p.Length > 0)
            .Select(p => p + Path.DirectorySeparatorChar).ToArray();
        bool changed = false;
        FolderLink ConvertLink(FolderLink item)
        {
            if (item.Browse || !desktops.Any(d => item.Path.StartsWith(d, StringComparison.OrdinalIgnoreCase))
                || !File.Exists(item.Path)) return item;
            try
            {
                string copy = Keep(item.Path);
                if (copy == item.Path) return item;
                changed = true;
                return item with { Path = copy };
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Program.Log(ex);
                return item;
            }
        }
        foreach (var layout in profile.Bars)
        {
            Profile.Map(layout.Bar.Pins, ConvertLink);
            foreach (var group in layout.Bar.Groups) Profile.Map(group.Folders, ConvertLink);
        }
        return changed;
    }
}
