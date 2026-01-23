using System;
using System.Linq;
using LiteDB;
using Copyfy.Models;
using Copyfy.Services;

namespace Copyfy.Repositories;

public class SettingsRepository
{
    private readonly ILiteCollection<AppSettings> _collection;
    private const string SettingsId = "settings-singleton";

    public SettingsRepository(DatabaseService dbService)
    {
        _collection = dbService.Database.GetCollection<AppSettings>("app_settings");
    }

    public AppSettings GetSettings()
    {
        var settings = _collection.FindById(SettingsId);
        if (settings == null)
        {
            settings = new AppSettings
            {
                Id = SettingsId,
                DeviceId = GetOrCreateDeviceId(),
                StartMinimized = false,
                GlobalHotkey = string.Empty,
                Language = "en",
                ThemeColors = new ThemeColors(),
                UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Version = 1
            };
            _collection.Insert(settings);
        }
        return settings;
    }

    public bool UpdateSettings(AppSettings settings)
    {
        var existing = _collection.FindById(SettingsId);
        if (existing == null) return false;
        
        settings.Id = SettingsId;
        settings.UpdatedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        settings.Version = existing.Version + 1;
        
        return _collection.Update(settings);
    }

    private static string GetOrCreateDeviceId()
    {
        // Generar un ID de dispositivo único basado en el nombre de máquina
        var machineName = Environment.MachineName;
        var userName = Environment.UserName;
        return $"{machineName}-{userName}";
    }
}
