using AutoVideoToGif.Models;

namespace AutoVideoToGif;

class Program
{
    static void Main(string[] args)
    {
        try
        {
            RunApplication(args);
        }
        catch (Exception ex)
        {
            Console.WriteLine("\n\nCRITICAL ERROR - Application crashed:");
            Console.WriteLine($"Message: {ex.Message}");
            Console.WriteLine($"Type: {ex.GetType().Name}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
            }
            Console.WriteLine($"\nStack Trace:\n{ex.StackTrace}");
            Console.WriteLine("\nPress any key to exit...");
            try
            {
                Console.ReadKey();
            }
            catch
            {
                // If ReadKey fails, wait a bit so user can see the error
                System.Threading.Thread.Sleep(5000);
            }
        }
    }

    static void RunApplication(string[] args)
    {
        // Ensure console output is flushed immediately
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        Console.WriteLine("Auto Video to GIF Converter");
        Console.WriteLine("===========================\n");

        var result = new ProcessingResult();

        try
        {
            // Load configuration
            var configManager = new ConfigManager();
            var config = configManager.LoadOrCreateConfig();
            Console.WriteLine($"Configuration loaded:");
            Console.WriteLine($"  GIF Resolution: {config.GifWidth}x{config.GifHeight}");
            Console.WriteLine($"  Snippet Duration: {config.SnippetDurationSeconds} seconds");
            Console.WriteLine($"  Note: Capture intervals are calculated automatically based on video duration");
            Console.WriteLine();

            // Get executable directory
            var executableDirectory = AppDomain.CurrentDomain.BaseDirectory;
            Console.WriteLine($"Scanning directory (including subdirectories): {executableDirectory}\n");

            // Find video files
            var videoProcessor = new VideoProcessor();
            var videoFiles = videoProcessor.FindVideoFiles(executableDirectory);
            result.VideosFound = videoFiles.Count;

            if (videoFiles.Count == 0)
            {
                Console.WriteLine("No video files found in the executable directory.");
                DisplaySummary(result);
                return;
            }

            Console.WriteLine($"Found {videoFiles.Count} video file(s).\n");

            // Initialize screenshot extractor (validates FFmpeg)
            ScreenshotExtractor? screenshotExtractor = null;
            try
            {
                screenshotExtractor = new ScreenshotExtractor(config);
            }
            catch (FileNotFoundException ex)
            {
                Console.WriteLine($"\nERROR: {ex.Message}");
                Console.WriteLine("\nPlease ensure FFmpeg is installed and available in your PATH,");
                Console.WriteLine("or specify the path in the auto-video-to-gif.config file.");
                result.Errors.Add(ex.Message);
                DisplaySummary(result);
                return;
            }
            catch (Exception ex)
            {
                var errorMsg = $"Error initializing screenshot extractor: {ex.Message}";
                Console.WriteLine($"\nERROR: {errorMsg}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                }
                result.Errors.Add(errorMsg);
                DisplaySummary(result);
                return;
            }

            var gifCreator = new GifCreator(config);
            var gifSegmentCreator = new GifSegmentCreator(config, screenshotExtractor.FfmpegPath);

            // Process each video
            for (int i = 0; i < videoFiles.Count; i++)
            {
                var videoPath = videoFiles[i];
                var videoName = Path.GetFileName(videoPath);
                Console.WriteLine($"[{i + 1}/{videoFiles.Count}] Processing: {videoName}");

                try
                {
                    // Check if GIF already exists
                    if (videoProcessor.GifExists(videoPath))
                    {
                        Console.WriteLine($"  GIF already exists, skipping...");
                        result.GifsSkipped++;
                        continue;
                    }

                    // Create temporary folder for processing
                    var tempFolder = Path.Combine(Path.GetTempPath(), $"auto-video-gif-{Guid.NewGuid()}");

                    try
                    {
                        var gifPath = videoProcessor.GetGifPath(videoPath);

                        // Extract video clips
                        var videoClips = screenshotExtractor.ExtractVideoClips(videoPath, tempFolder);

                        if (videoClips.Count == 0)
                        {
                            throw new Exception("No video clips were extracted");
                        }

                        // Convert video clips to GIF segments
                        var gifSegments = gifSegmentCreator.ConvertVideoClipsToGifSegments(videoClips, tempFolder);

                        if (gifSegments.Count == 0)
                        {
                            throw new Exception("No GIF segments were created");
                        }

                        // Combine GIF segments into final GIF
                        gifCreator.CreateGifFromAnimatedSegments(gifSegments, gifPath, screenshotExtractor.FfmpegPath);
                        result.GifsCreated++;
                    }
                    finally
                    {
                        // Clean up temporary folder
                        try
                        {
                            if (Directory.Exists(tempFolder))
                            {
                                Directory.Delete(tempFolder, true);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"  Warning: Could not delete temp folder: {ex.Message}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    var errorMsg = $"Error processing {videoName}: {ex.Message}";
                    Console.WriteLine($"  ERROR: {errorMsg}");
                    if (ex.InnerException != null)
                    {
                        Console.WriteLine($"    Inner: {ex.InnerException.Message}");
                    }
                    result.Errors.Add(errorMsg);
                }

                Console.WriteLine();
            }
        }
        catch (Exception ex)
        {
            var errorMsg = $"Fatal error: {ex.Message}";
            Console.WriteLine($"ERROR: {errorMsg}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner Exception: {ex.InnerException.Message}");
            }
            result.Errors.Add(errorMsg);
        }

        // Display summary
        DisplaySummary(result);
    }

    private static void DisplaySummary(ProcessingResult result)
    {
        Console.WriteLine("===========================");
        Console.WriteLine("Summary");
        Console.WriteLine("===========================");
        Console.WriteLine($"Videos Found:    {result.VideosFound}");
        Console.WriteLine($"GIFs Created:   {result.GifsCreated}");
        Console.WriteLine($"GIFs Skipped:   {result.GifsSkipped}");

        if (result.Errors.Count > 0)
        {
            Console.WriteLine($"\nErrors: {result.Errors.Count}");
            foreach (var error in result.Errors)
            {
                Console.WriteLine($"  - {error}");
            }
        }

        Console.WriteLine("\nPress any key to exit...");
        try
        {
            Console.ReadKey();
        }
        catch
        {
            // If ReadKey fails (e.g., no console), wait a bit
            System.Threading.Thread.Sleep(3000);
        }
    }
}
