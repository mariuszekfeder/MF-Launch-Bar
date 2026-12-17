public sealed record DriveRule(bool Hidden = false, int? Threshold = null);

public sealed record DiskOptions
{
    public Dictionary<string, DriveRule> Rules { get; set; } = [];
    public int Rows { get; set; } = 2;
    public int Height { get; set; } = 26;
    public int Threshold { get; set; } = 10;
    public bool OnlyListed { get; set; }
    public bool Removable { get; set; } = true;
    public bool Letter { get; set; } = true;
    public int LetterGap { get; set; } = 5;
    public bool Free { get; set; } = true;
    public bool Total { get; set; }
    public bool Percent { get; set; }
    public int Graph { get; set; } = 1;
    public string FontName { get; set; } = "Segoe UI Semibold";
    public float Points { get; set; } = 11;
    public FontStyle Style { get; set; }
    public int? FreeColor { get; set; }
    public int? UsedColor { get; set; }
    public int AlarmColor { get; set; } = Color.Coral.ToArgb();

    public bool Visible(DriveSpace drive)
    {
        if (drive.Removable && !Removable) return false;
        return Rules.TryGetValue(drive.Root, out var rule) ? !rule.Hidden : !OnlyListed;
    }

    public string Caption(DriveSpace drive, bool separateLetter = false)
    {
        var parts = new List<string>();
        if (Letter && !separateLetter) parts.Add(drive.Root[..1]);
        if (Free) parts.Add($"{drive.Free / 1073741824d:0.#}G");
        if (Total) parts.Add((Free ? "/ " : "") + $"{drive.Total / 1073741824d:0.#}G");
        if (Percent) parts.Add($"{drive.Fraction * 100:0.#}%");
        return parts.Count == 0 && !(Letter && separateLetter) ? drive.Root[..1] : string.Join("  ", parts);
    }

    public bool Alarm(DriveSpace drive)
    {
        int limit = Rules.GetValueOrDefault(drive.Root)?.Threshold ?? Threshold;
        return drive.Fraction * 100 < Math.Clamp(limit, 0, 100);
    }
}

public sealed record ClockOptions
{
    public string FontName { get; set; } = "Consolas";
    public float Points { get; set; } = 19;
    public FontStyle Style { get; set; } = FontStyle.Bold;
    public string? Format { get; set; }
    public string? Zone { get; set; }
    public bool Date { get; set; }
    public bool Center { get; set; } = true;
    public string? Name { get; set; }

    public string Display(bool seconds)
    {
        var now = DateTimeOffset.Now;
        if (!string.IsNullOrEmpty(Zone) && TimeZoneInfo.TryFindSystemTimeZoneById(Zone, out var zone))
            now = TimeZoneInfo.ConvertTime(now, zone);
        string time;
        try { time = now.ToString(string.IsNullOrWhiteSpace(Format) ? (seconds ? "HH:mm:ss" : "HH:mm") : Format); }
        catch (FormatException) { time = now.ToString("HH:mm:ss"); }
        if (!string.IsNullOrWhiteSpace(Name)) time = Name + "  " + time;
        return Date ? time + Environment.NewLine + now.ToString("dd.MM.yyyy") : time;
    }
}

