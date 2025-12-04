using System.Text.Json;
using AutoVideoToGif.Models;

namespace AutoVideoToGif;

public class ConfigManager
{
    private const string ConfigFileName = "auto-video-to-gif.config";
    private readonly string _configPath;

    public ConfigManager(string? configPath = null)
    {
        _configPath = configPath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigFileName);
    }

    public AppConfig LoadOrCreateConfig()
    {
        if (File.Exists(_configPath))
        {
            try
            {
                var json = File.ReadAllText(_configPath);
                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
                };
                var config = JsonSerializer.Deserialize<AppConfig>(json, options);
                if (config != null)
                {
                    // Ensure minimum values for backward compatibility
                    if (config.GifWidth <= 0)
                    {
                        config.GifWidth = 480;
                    }
                    if (config.GifHeight <= 0)
                    {
                        config.GifHeight = 270;
                    }
                    // SnippetDurationSeconds defaults to 5 in the model, so no need to check
                    if (config.SnippetDurationSeconds <= 0)
                    {
                        config.SnippetDurationSeconds = 5;
                    }
                    // Note: Capture intervals are calculated automatically based on video duration
                    return config;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not read config file: {ex.Message}");
                Console.WriteLine("Creating new config file with default values.");
            }
        }

        // Create default config
        var defaultConfig = new AppConfig();
        SaveConfig(defaultConfig);
        return defaultConfig;
    }

    private void SaveConfig(AppConfig config)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            };
            var json = JsonSerializer.Serialize(config, options);
            File.WriteAllText(_configPath, json);
            Console.WriteLine($"Config file created/updated: {_configPath}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving config file: {ex.Message}");
        }
    }
}

