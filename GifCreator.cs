using System.Drawing;
using System.Drawing.Imaging;
using AutoVideoToGif.Models;

namespace AutoVideoToGif;

public class GifCreator
{
    private readonly AppConfig _config;

    public GifCreator(AppConfig config)
    {
        _config = config;
    }

    private void AddLoopExtension(string gifPath)
    {
        try
        {
            // Read the GIF file
            byte[] gifBytes = File.ReadAllBytes(gifPath);

            // Check if loop extension already exists
            bool hasLoopExtension = false;
            for (int i = 0; i < gifBytes.Length - 19; i++)
            {
                // Look for NETSCAPE2.0 extension (0x21 0xFF 0x0B "NETSCAPE2.0")
                if (gifBytes[i] == 0x21 && gifBytes[i + 1] == 0xFF &&
                    gifBytes[i + 2] == 0x0B &&
                    System.Text.Encoding.ASCII.GetString(gifBytes, i + 3, 11) == "NETSCAPE2.0")
                {
                    hasLoopExtension = true;
                    break;
                }
            }

            if (hasLoopExtension)
            {
                return; // Already has loop extension
            }

            // Find the position to insert the loop extension (after the header and before first image)
            // GIF header is typically: GIF89a (6 bytes) + Logical Screen Descriptor (7 bytes)
            // We'll insert after the logical screen descriptor
            int insertPosition = -1;

            // Look for the first image separator (0x2C) or extension introducer (0x21)
            for (int i = 13; i < gifBytes.Length - 1; i++)
            {
                if (gifBytes[i] == 0x21 && gifBytes[i + 1] != 0xFF) // Extension but not application extension
                {
                    insertPosition = i;
                    break;
                }
                else if (gifBytes[i] == 0x2C) // Image separator
                {
                    insertPosition = i;
                    break;
                }
            }

            if (insertPosition == -1)
            {
                // Fallback: insert after logical screen descriptor (typically at position 13)
                insertPosition = 13;
            }

            // Create the NETSCAPE2.0 loop extension block
            // Structure: 0x21 0xFF 0x0B "NETSCAPE2.0" 0x03 0x01 [loop count low] [loop count high] 0x00
            // Loop count: 0x0000 = infinite loop
            byte[] loopExtension = new byte[]
            {
                0x21, 0xFF, 0x0B, // Extension introducer, Application extension label, Block size
                0x4E, 0x45, 0x54, 0x53, 0x43, 0x41, 0x50, 0x45, 0x32, 0x2E, 0x30, // "NETSCAPE2.0"
                0x03, 0x01, // Sub-block size, Loop sub-block ID
                0x00, 0x00, // Loop count (0 = infinite)
                0x00 // Block terminator
            };

            // Insert the loop extension
            byte[] newGifBytes = new byte[gifBytes.Length + loopExtension.Length];
            Array.Copy(gifBytes, 0, newGifBytes, 0, insertPosition);
            Array.Copy(loopExtension, 0, newGifBytes, insertPosition, loopExtension.Length);
            Array.Copy(gifBytes, insertPosition, newGifBytes, insertPosition + loopExtension.Length, gifBytes.Length - insertPosition);

            // Write the modified GIF
            File.WriteAllBytes(gifPath, newGifBytes);
        }
        catch (Exception ex)
        {
            // If adding loop extension fails, log but don't fail the entire operation
            Console.WriteLine($"  Warning: Could not add loop extension: {ex.Message}");
        }
    }

    public void CreateGifFromAnimatedSegments(List<string> gifSegmentPaths, string outputPath, string ffmpegPath)
    {
        if (gifSegmentPaths.Count == 0)
        {
            throw new ArgumentException("No GIF segments provided", nameof(gifSegmentPaths));
        }

        try
        {
            Console.WriteLine($"  Combining {gifSegmentPaths.Count} animated GIF segments...");

            // If only one segment, just copy it
            if (gifSegmentPaths.Count == 1)
            {
                File.Copy(gifSegmentPaths[0], outputPath, true);
                AddLoopExtension(outputPath);
                Console.WriteLine($"  GIF created: {Path.GetFileName(outputPath)}");
                return;
            }

            // For large numbers of segments, use batch concatenation to avoid command line length limits
            // Windows command line limit is ~8191 characters
            const int maxSegmentsPerBatch = 20; // Conservative limit to stay under command line length

            try
            {
                if (gifSegmentPaths.Count > maxSegmentsPerBatch)
                {
                    Console.WriteLine($"    Using batch concatenation for {gifSegmentPaths.Count} segments (batches of {maxSegmentsPerBatch})...");
                    ConcatenateInBatches(gifSegmentPaths, outputPath, ffmpegPath, maxSegmentsPerBatch);
                }
                else
                {
                    // Use single FFmpeg call for smaller numbers
                    ConcatenateWithSingleCall(gifSegmentPaths, outputPath, ffmpegPath);
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Error concatenating GIF segments: {ex.Message}", ex);
            }
        }
        catch (Exception ex)
        {
            throw new Exception($"Error creating GIF from animated segments: {ex.Message}", ex);
        }
    }

    private void ConcatenateWithSingleCall(List<string> gifSegmentPaths, string outputPath, string ffmpegPath)
    {
        // Build input arguments
        var inputArgs = new System.Text.StringBuilder();
        foreach (var path in gifSegmentPaths)
        {
            inputArgs.Append($"-i \"{path}\" ");
        }

        // Build filter_complex: [0:v][1:v][2:v]...concat=n=N:v=1[out]
        var filterInputs = string.Join("", gifSegmentPaths.Select((_, idx) => $"[{idx}:v]"));
        var filterComplex = $"{filterInputs}concat=n={gifSegmentPaths.Count}:v=1[out]";

        Console.WriteLine($"    Building FFmpeg command for {gifSegmentPaths.Count} segments...");

        var processInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = ffmpegPath,
            Arguments = $"{inputArgs}-filter_complex \"{filterComplex}\" -map \"[out]\" -y \"{outputPath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        Console.WriteLine($"    Starting FFmpeg concatenation (this may take a while for {gifSegmentPaths.Count} segments)...");

        using var process = System.Diagnostics.Process.Start(processInfo);
        if (process != null)
        {
            // Capture error output asynchronously
            var errorOutput = new System.Text.StringBuilder();
            process.ErrorDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    errorOutput.AppendLine(e.Data);
                    // Show progress from FFmpeg output
                    if (e.Data.Contains("frame=") || e.Data.Contains("time="))
                    {
                        Console.Write($"\r    {e.Data.Trim()}");
                    }
                }
            };
            process.BeginErrorReadLine();

            // Also read standard output
            var standardOutput = new System.Text.StringBuilder();
            process.OutputDataReceived += (sender, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    standardOutput.AppendLine(e.Data);
                }
            };
            process.BeginOutputReadLine();

            process.WaitForExit();
            Console.WriteLine(); // New line after progress output

            if (process.ExitCode == 0 && File.Exists(outputPath))
            {
                // Add looping extension
                AddLoopExtension(outputPath);
                Console.WriteLine($"  GIF created: {Path.GetFileName(outputPath)}");
            }
            else
            {
                var errorMsg = errorOutput.ToString();
                var stdOut = standardOutput.ToString();
                var fullError = $"Exit code: {process.ExitCode}";
                if (!string.IsNullOrWhiteSpace(errorMsg))
                {
                    fullError += $"\nFFmpeg error output:\n{errorMsg}";
                }
                if (!string.IsNullOrWhiteSpace(stdOut))
                {
                    fullError += $"\nFFmpeg standard output:\n{stdOut}";
                }
                throw new Exception($"FFmpeg concat failed: {fullError}");
            }
        }
        else
        {
            throw new Exception("Failed to start FFmpeg process");
        }
    }

    private void ConcatenateInBatches(List<string> gifSegmentPaths, string outputPath, string ffmpegPath, int batchSize)
    {
        var tempDir = Path.GetDirectoryName(outputPath) ?? Path.GetTempPath();
        var intermediateFiles = new List<string>();

        try
        {
            // Process in batches and accumulate results
            for (int batchStart = 0; batchStart < gifSegmentPaths.Count; batchStart += batchSize)
            {
                var batchEnd = Math.Min(batchStart + batchSize, gifSegmentPaths.Count);
                var batch = gifSegmentPaths.Skip(batchStart).Take(batchEnd - batchStart).ToList();
                var batchNum = (batchStart / batchSize) + 1;
                var totalBatches = (int)Math.Ceiling((double)gifSegmentPaths.Count / batchSize);

                Console.WriteLine($"    Processing batch {batchNum}/{totalBatches} ({batch.Count} segments)...");

                // Always create intermediate file for batches
                var batchOutput = Path.Combine(tempDir, $"batch_{batchNum}_{Guid.NewGuid()}.gif");
                intermediateFiles.Add(batchOutput);

                // Concatenate this batch
                ConcatenateWithSingleCall(batch, batchOutput, ffmpegPath);
            }

            // Now concatenate all intermediate batch files into final output
            if (intermediateFiles.Count > 1)
            {
                Console.WriteLine($"    Concatenating {intermediateFiles.Count} intermediate batches into final GIF...");
                ConcatenateWithSingleCall(intermediateFiles, outputPath, ffmpegPath);
            }
            else if (intermediateFiles.Count == 1)
            {
                // Only one batch, just copy it
                File.Copy(intermediateFiles[0], outputPath, true);
                AddLoopExtension(outputPath);
                Console.WriteLine($"  GIF created: {Path.GetFileName(outputPath)}");
            }
        }
        finally
        {
            // Clean up intermediate files
            foreach (var tempFile in intermediateFiles)
            {
                try
                {
                    if (File.Exists(tempFile))
                    {
                        File.Delete(tempFile);
                    }
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }
    }
}

