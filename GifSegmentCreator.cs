using AutoVideoToGif.Models;

namespace AutoVideoToGif;

public class GifSegmentCreator
{
    private readonly AppConfig _config;
    private readonly string _ffmpegPath;

    public GifSegmentCreator(AppConfig config, string ffmpegPath)
    {
        _config = config;
        _ffmpegPath = ffmpegPath;
    }

    public string ConvertVideoClipToGif(string videoClipPath, string outputGifPath)
    {
        try
        {
            // Use unique palette file name to avoid conflicts
            var tempDir = Path.GetDirectoryName(outputGifPath) ?? Path.GetTempPath();
            var palettePath = Path.Combine(tempDir, $"palette_{Guid.NewGuid()}.png");

            // Use FFmpeg to convert video clip to animated GIF
            // Optimize for file size: reduce fps, use palette, scale
            var processInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-i \"{videoClipPath}\" -vf \"fps=10,scale={_config.GifWidth}:{_config.GifHeight}:flags=lanczos,palettegen\" -y \"{palettePath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            // Generate palette
            using (var process = System.Diagnostics.Process.Start(processInfo))
            {
                if (process != null)
                {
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
                    if (process.ExitCode != 0)
                    {
                        var errorMsg = errorOutput.ToString();
                        throw new Exception($"Palette generation failed: {errorMsg.Substring(0, Math.Min(200, errorMsg.Length))}");
                    }
                }
            }

            // Convert video to GIF using palette
            processInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = _ffmpegPath,
                Arguments = $"-i \"{videoClipPath}\" -i \"{palettePath}\" -lavfi \"fps=10,scale={_config.GifWidth}:{_config.GifHeight}:flags=lanczos[x];[x][1:v]paletteuse\" -y \"{outputGifPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var convertProcess = System.Diagnostics.Process.Start(processInfo);
            if (convertProcess != null)
            {
                var errorOutput = new System.Text.StringBuilder();
                convertProcess.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                    {
                        errorOutput.AppendLine(e.Data);
                    }
                };
                convertProcess.BeginErrorReadLine();

                convertProcess.WaitForExit();
                if (convertProcess.ExitCode == 0 && File.Exists(outputGifPath))
                {
                    // Clean up palette file
                    try
                    {
                        if (File.Exists(palettePath))
                        {
                            File.Delete(palettePath);
                        }
                    }
                    catch
                    {
                        // Ignore palette cleanup errors
                    }
                    return outputGifPath;
                }
                else
                {
                    var errorMsg = errorOutput.ToString();
                    throw new Exception($"FFmpeg conversion failed (exit code: {convertProcess.ExitCode}): {errorMsg.Substring(0, Math.Min(200, errorMsg.Length))}");
                }
            }

            throw new Exception("FFmpeg process could not be started");
        }
        catch (Exception ex)
        {
            throw new Exception($"Error converting video clip to GIF: {ex.Message}", ex);
        }
    }

    public List<string> ConvertVideoClipsToGifSegments(List<string> videoClipPaths, string tempFolder)
    {
        var gifSegments = new List<string>();

        try
        {
            Console.WriteLine($"  Converting {videoClipPaths.Count} video clips to GIF segments...");

            for (int i = 0; i < videoClipPaths.Count; i++)
            {
                var clipPath = videoClipPaths[i];
                var segmentPath = Path.Combine(tempFolder, $"segment_{i:D4}.gif");

                // Progress logging
                if ((i + 1) % 5 == 0 || i == 0 || i == videoClipPaths.Count - 1)
                {
                    Console.WriteLine($"    Converting clip {i + 1}/{videoClipPaths.Count} to GIF segment...");
                }

                try
                {
                    var result = ConvertVideoClipToGif(clipPath, segmentPath);
                    if (File.Exists(result))
                    {
                        gifSegments.Add(result);
                        if ((i + 1) % 5 == 0 || i == 0 || i == videoClipPaths.Count - 1)
                        {
                            Console.WriteLine($"    Segment {i + 1}/{videoClipPaths.Count} created successfully");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"    Warning: Failed to convert clip {i + 1}: {ex.Message}");
                }
            }

            Console.WriteLine($"  Created {gifSegments.Count}/{videoClipPaths.Count} GIF segments successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error converting video clips to GIF segments: {ex.Message}");
        }

        return gifSegments;
    }
}

