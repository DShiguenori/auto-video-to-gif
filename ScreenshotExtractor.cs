using AutoVideoToGif.Models;

namespace AutoVideoToGif;

public class ScreenshotExtractor
{
    private readonly AppConfig _config;
    private readonly string _ffmpegPath;

    public string FfmpegPath => _ffmpegPath;

    public ScreenshotExtractor(AppConfig config)
    {
        _config = config;
        _ffmpegPath = FindFfmpeg(config.FfmpegPath);

        if (string.IsNullOrEmpty(_ffmpegPath))
        {
            throw new FileNotFoundException(
                "FFmpeg not found. Please install FFmpeg and ensure it's in your PATH, " +
                "or specify the path in the config file.");
        }
    }

    private string FindFfmpeg(string? customPath)
    {
        // Check custom path first
        if (!string.IsNullOrEmpty(customPath) && File.Exists(customPath))
        {
            return customPath;
        }

        // Check common FFmpeg executable names
        var ffmpegNames = new[] { "ffmpeg.exe", "ffmpeg" };

        // Check in PATH
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (!string.IsNullOrEmpty(pathEnv))
        {
            var paths = pathEnv.Split(Path.PathSeparator);
            foreach (var path in paths)
            {
                foreach (var name in ffmpegNames)
                {
                    var fullPath = Path.Combine(path, name);
                    if (File.Exists(fullPath))
                    {
                        return fullPath;
                    }
                }
            }
        }

        // Check current directory
        foreach (var name in ffmpegNames)
        {
            var currentDirPath = Path.Combine(Directory.GetCurrentDirectory(), name);
            if (File.Exists(currentDirPath))
            {
                return currentDirPath;
            }
        }

        return string.Empty;
    }

    public double GetVideoDuration(string videoPath)
    {
        try
        {
            var processInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-i \"{videoPath}\" 2>&1",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(processInfo);
            if (process == null)
            {
                return 0;
            }

            var output = process.StandardError.ReadToEnd();
            process.WaitForExit();

            // Parse duration from FFmpeg output
            // Format: Duration: HH:MM:SS.mmm
            var durationMatch = System.Text.RegularExpressions.Regex.Match(
                output,
                @"Duration:\s*(\d{2}):(\d{2}):(\d{2})\.(\d{2})");

            if (durationMatch.Success)
            {
                var hours = int.Parse(durationMatch.Groups[1].Value);
                var minutes = int.Parse(durationMatch.Groups[2].Value);
                var seconds = int.Parse(durationMatch.Groups[3].Value);
                var centiseconds = int.Parse(durationMatch.Groups[4].Value);

                return hours * 3600 + minutes * 60 + seconds + centiseconds / 100.0;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting video duration: {ex.Message}");
        }

        return 0;
    }

    /// <summary>
    /// Calculates optimal capture interval based on video duration using diminishing returns.
    /// Algorithm ensures good preview coverage for short videos while keeping file size reasonable for long videos.
    /// 
    /// Strategy:
    /// - Short videos (< 2 min): 4-6 segments for good preview coverage
    /// - Medium videos (2-10 min): 6-10 segments with logarithmic growth
    /// - Long videos (10-30 min): 10-12 segments (slower growth)
    /// - Very long videos (> 30 min): 12-15 segments (minimal growth to control file size)
    /// 
    /// Examples:
    /// - 60s video → 4 segments → 15s interval
    /// - 30min (1800s) video → 6 segments → 300s (5min) interval
    /// </summary>
    private int CalculateOptimalInterval(double videoDuration)
    {
        // Ensure minimum duration of 1 second
        if (videoDuration < 1)
        {
            return 1;
        }

        int targetSegments;

        if (videoDuration < 120) // Less than 2 minutes
        {
            // Short videos: 4 segments minimum for good preview
            targetSegments = 4;
        }
        else if (videoDuration < 600) // 2-10 minutes
        {
            // Medium videos: logarithmic growth from 4 to 10 segments
            // Using log base 10: log10(120) ≈ 2.08, log10(600) ≈ 2.78
            // Scale: (log10(duration/60) - log10(2)) / (log10(10) - log10(2)) * 6 + 4
            var logRatio = (Math.Log10(videoDuration / 60.0) - Math.Log10(2.0)) / (Math.Log10(10.0) - Math.Log10(2.0));
            targetSegments = 4 + (int)Math.Round(logRatio * 6); // 4 to 10 segments
        }
        else if (videoDuration < 1800) // 10-30 minutes
        {
            // Long videos: slower growth from 10 to 12 segments
            // Linear interpolation: 10 + (duration - 600) / (1800 - 600) * 2
            var ratio = (videoDuration - 600) / 1200.0;
            targetSegments = 10 + (int)Math.Round(ratio * 2); // 10 to 12 segments
        }
        else // More than 30 minutes
        {
            // Very long videos: minimal growth to control file size
            // Logarithmic: 12 + log10(duration/1800) * 3, capped at 15
            var logGrowth = Math.Log10(videoDuration / 1800.0) * 3;
            targetSegments = Math.Min(15, 12 + (int)Math.Round(logGrowth));
        }

        // Calculate interval from target segments
        var interval = (int)Math.Floor(videoDuration / targetSegments);

        // Ensure minimum interval of 1 second and maximum of 600 seconds (10 minutes)
        interval = Math.Max(1, Math.Min(600, interval));

        Console.WriteLine($"  Video duration: {videoDuration:F1}s → Calculated {targetSegments} segments → Interval: {interval}s");

        return interval;
    }

    public List<string> ExtractScreenshots(string videoPath, string tempFolder)
    {
        var screenshots = new List<string>();

        try
        {
            // Create temp folder if it doesn't exist
            if (!Directory.Exists(tempFolder))
            {
                Directory.CreateDirectory(tempFolder);
            }

            var duration = GetVideoDuration(videoPath);
            if (duration <= 0)
            {
                throw new Exception("Could not determine video duration");
            }

            // Calculate optimal interval based on video duration
            var interval = CalculateOptimalInterval(duration);
            var screenshotCount = (int)Math.Ceiling(duration / interval);

            // Ensure at least one screenshot
            if (screenshotCount == 0)
            {
                screenshotCount = 1;
            }

            Console.WriteLine($"  Extracting {screenshotCount} screenshots from {duration:F1}s video...");

            // Extract screenshots using FFmpeg
            for (int i = 0; i < screenshotCount; i++)
            {
                var timestamp = i * interval;
                var outputPath = Path.Combine(tempFolder, $"frame_{i:D4}.png");

                var processInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _ffmpegPath,
                    Arguments = $"-ss {timestamp} -i \"{videoPath}\" -vf \"scale={_config.GifWidth}:{_config.GifHeight}\" -vframes 1 -y \"{outputPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = System.Diagnostics.Process.Start(processInfo);
                if (process != null)
                {
                    process.WaitForExit();
                    if (process.ExitCode == 0 && File.Exists(outputPath))
                    {
                        screenshots.Add(outputPath);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error extracting screenshots: {ex.Message}");
        }

        return screenshots;
    }

    public List<string> ExtractVideoClips(string videoPath, string tempFolder)
    {
        var videoClips = new List<string>();

        try
        {
            // Create temp folder if it doesn't exist
            if (!Directory.Exists(tempFolder))
            {
                Directory.CreateDirectory(tempFolder);
            }

            var duration = GetVideoDuration(videoPath);
            if (duration <= 0)
            {
                throw new Exception("Could not determine video duration");
            }

            // Calculate optimal interval based on video duration
            var interval = CalculateOptimalInterval(duration);
            var snippetDuration = _config.SnippetDurationSeconds;

            // Adjust snippet duration if it's longer than the calculated interval
            if (snippetDuration > interval)
            {
                // Make snippet duration slightly shorter than interval to ensure no overlap
                snippetDuration = Math.Max(1, interval - 1);
                Console.WriteLine($"  Adjusting snippet duration to {snippetDuration}s to fit within interval of {interval}s");
            }

            var clipCount = (int)Math.Ceiling(duration / interval);

            // Ensure at least one clip
            if (clipCount == 0)
            {
                clipCount = 1;
            }

            Console.WriteLine($"  Extracting {clipCount} video clips ({snippetDuration}s each) from {duration:F1}s video...");

            // Extract video clips using FFmpeg
            for (int i = 0; i < clipCount; i++)
            {
                var startTime = i * interval;

                // Ensure clip doesn't extend beyond video end
                var actualDuration = Math.Min(snippetDuration, duration - startTime);
                if (actualDuration <= 0)
                {
                    break; // No more clips can be extracted
                }

                var outputPath = Path.Combine(tempFolder, $"clip_{i:D4}.mp4");

                // Progress logging
                if ((i + 1) % 10 == 0 || i == 0 || i == clipCount - 1)
                {
                    Console.WriteLine($"    Extracting clip {i + 1}/{clipCount} (at {startTime}s)...");
                }

                var processInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _ffmpegPath,
                    Arguments = $"-ss {startTime} -i \"{videoPath}\" -t {actualDuration} -vf \"scale={_config.GifWidth}:{_config.GifHeight}\" -c:v libx264 -preset fast -crf 23 -an -y \"{outputPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = System.Diagnostics.Process.Start(processInfo);
                if (process != null)
                {
                    // Read error output asynchronously to prevent blocking
                    var errorOutput = new System.Text.StringBuilder();
                    process.ErrorDataReceived += (sender, e) =>
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            errorOutput.AppendLine(e.Data);
                        }
                    };
                    process.BeginErrorReadLine();

                    process.WaitForExit();

                    if (process.ExitCode == 0 && File.Exists(outputPath))
                    {
                        videoClips.Add(outputPath);
                        if ((i + 1) % 10 == 0 || i == 0 || i == clipCount - 1)
                        {
                            Console.WriteLine($"    Clip {i + 1}/{clipCount} extracted successfully");
                        }
                    }
                    else
                    {
                        var errorMsg = errorOutput.ToString();
                        if (!string.IsNullOrWhiteSpace(errorMsg))
                        {
                            Console.WriteLine($"    Warning: Failed to extract clip {i + 1} at {startTime}s. FFmpeg error: {errorMsg.Substring(0, Math.Min(200, errorMsg.Length))}");
                        }
                        else
                        {
                            Console.WriteLine($"    Warning: Failed to extract clip {i + 1} at {startTime}s (exit code: {process.ExitCode})");
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"    Error: Could not start FFmpeg process for clip {i + 1}");
                }
            }

            Console.WriteLine($"  Extracted {videoClips.Count}/{clipCount} video clips successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error extracting video clips: {ex.Message}");
        }

        return videoClips;
    }
}

