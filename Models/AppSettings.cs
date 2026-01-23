using System;

namespace Copyfy.Models;

public class AppSettings
{
    public string Id { get; set; } = "settings-singleton";
    public string DeviceId { get; set; } = string.Empty;
    public bool StartMinimized { get; set; }
    public string GlobalHotkey { get; set; } = string.Empty;
    public string Language { get; set; } = "en";
    public ThemeColors ThemeColors { get; set; } = new();
    public long UpdatedAt { get; set; }
    public int Version { get; set; }
}
