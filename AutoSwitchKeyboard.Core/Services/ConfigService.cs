using AutoSwitchKeyboard.Core.Models;
using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoSwitchKeyboard.Core.Services;

public class ConfigService
{
    private readonly string _configPath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ConfigService(string? path = null)
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AutoSwitchKeyboard");
        Directory.CreateDirectory(dir);
        _configPath = path ?? Path.Combine(dir, "config.json");
    }

    public string ConfigPath => _configPath;

    public AppConfig Load()
    {
        if (!File.Exists(_configPath))
        {
            var cfg = new AppConfig();
            Save(cfg);
            return cfg;
        }
        var json = File.ReadAllText(_configPath);
        return JsonSerializer.Deserialize<AppConfig>(json, _jsonOptions) ?? new AppConfig();
    }

    public void Save(AppConfig config)
    {
        var now = DateTime.Now;
        foreach (var r in config.Mappings)
        {
            if (r.LastModified == null)
                r.LastModified = now;
        }
        var json = JsonSerializer.Serialize(config, _jsonOptions);
        File.WriteAllText(_configPath, json);
    }
}
