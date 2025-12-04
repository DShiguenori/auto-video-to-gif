# Auto Video to GIF Converter

A C# .NET 8 console application that automatically converts video files to animated GIF previews by extracting short video snippets at automatically calculated intervals and combining them into lightweight animated GIF files.

## Purpose

This application serves as a tool to automatically generate visual preview GIFs from video files. It scans the directory where the executable is located (including subdirectories), detects all video files, and creates corresponding animated GIF files that provide a quick visual preview of the video content. The GIFs are built from short animated video snippets extracted at optimal intervals throughout the video duration, automatically calculated based on video length to ensure good preview coverage while keeping file sizes reasonable.

## Features

-   **Automatic Video Detection**: Recursively scans the executable directory and subdirectories for common video formats (MP4, AVI, MOV, MKV, WebM, FLV, WMV, M4V, 3GP, OGV)
-   **Smart Interval Calculation**: Automatically calculates optimal capture intervals based on video duration using diminishing returns algorithm
-   Short videos (< 2 min): 4 segments for good preview coverage
-   Medium videos (2-10 min): 6-10 segments with logarithmic growth
-   Long videos (10-30 min): 10-12 segments (slower growth)
-   Very long videos (> 30 min): 12-15 segments (minimal growth to control file size)
-   **Animated Snippets**: Creates GIFs from short animated video segments (default: 5 seconds each) for dynamic previews
-   **Optimized GIF Output**: Creates GIFs at 480×270 pixels (16:9 aspect ratio) for small file sizes
-   **Smart Processing**: Automatically skips videos that already have corresponding GIF files
-   **Temporary File Management**: Automatically cleans up temporary files after GIF creation
-   **Progress Reporting**: Displays real-time progress and a comprehensive summary report
-   **Error Handling**: Graceful error handling with detailed error messages
-   **FFmpeg Integration**: Uses FFmpeg for reliable video processing, clip extraction, and GIF conversion
-   **Infinite Looping**: GIFs automatically loop infinitely for continuous playback

## Requirements

-   **.NET 8.0 SDK** or later
-   **FFmpeg** installed and available in your system PATH, or specify the path in the configuration file
-   **Windows** (due to System.Drawing.Common dependencies)

## Installation

### For End Users (Using Pre-built Release)

1. Download the latest release `AutoVideoToGif.exe` (single-file executable)
2. Install FFmpeg:
    - Download from [FFmpeg official website](https://ffmpeg.org/download.html)
    - Add FFmpeg to your system PATH, or note the path to the executable
3. Place `AutoVideoToGif.exe` in the directory containing your video files
4. Run `AutoVideoToGif.exe`

**Note**: The single-file executable is self-contained and does not require .NET 8.0 to be installed.

### For Developers (Building from Source)

1. Clone or download this repository
2. Ensure you have .NET 8.0 SDK installed
3. Install FFmpeg:
    - Download from [FFmpeg official website](https://ffmpeg.org/download.html)
    - Add FFmpeg to your system PATH, or note the path to the executable
4. Build the project:

    ```bash
    cd AutoVideoToGif
    dotnet build
    ```

    For release builds, see the "Building for Release Distribution" section in the Developer Guide.

## Configuration

On first run, the application automatically creates a configuration file named `auto-video-to-gif.config` in the same directory as the executable. The configuration file uses JSON format with the following settings:

```json
{
    "GifWidth": 480,
    "GifHeight": 270,
    "SnippetDurationSeconds": 5,
    "FfmpegPath": null
}
```

### Configuration Options

-   **GifWidth** (default: 480): The width of the output GIF in pixels.
-   **GifHeight** (default: 270): The height of the output GIF in pixels.
-   **SnippetDurationSeconds** (default: 5): The duration in seconds of each animated video snippet that will be converted to a GIF segment. Each snippet is extracted at automatically calculated intervals based on the video duration.
-   **FfmpegPath** (default: null): Optional path to the FFmpeg executable. If null or empty, the application will search for FFmpeg in the system PATH.

**Note**: Capture intervals are automatically calculated based on video duration using a diminishing returns algorithm. This ensures good preview coverage for short videos while keeping file sizes reasonable for longer videos. The algorithm targets 4-15 segments depending on video length.

## Usage

1. Place the executable (`AutoVideoToGif.exe`) in the directory containing your video files
    - If using the single-file release version, just copy the `.exe` file
    - If using the multi-file version, copy all files from the `publish/` folder
2. Run the executable:
    ```bash
    AutoVideoToGif.exe
    ```
3. The application will:
    - Load or create the configuration file
    - Scan the directory for video files
    - Process each video file (skipping those with existing GIFs)
    - Display progress for each video
    - Show a summary report when finished

### Output

-   GIF files are created in the same directory as the source video files
-   GIF filenames match the video filenames (e.g., `video.mp4` → `video.gif`)
-   The application displays a summary showing:
    -   Total videos found
    -   Number of GIFs created
    -   Number of GIFs skipped (already existed)
    -   Any errors encountered

## Project Structure

```
AutoVideoToGif/
├── Program.cs                 # Main entry point and orchestration
├── ConfigManager.cs           # Configuration file management
├── VideoProcessor.cs          # Video file detection and path management
├── ScreenshotExtractor.cs     # FFmpeg integration for video clip extraction
├── GifSegmentCreator.cs       # Converts video clips to animated GIF segments
├── GifCreator.cs              # Combines GIF segments into final animated GIF
├── Models/
│   ├── AppConfig.cs           # Configuration model
│   └── ProcessingResult.cs    # Processing statistics model
└── AutoVideoToGif.csproj      # Project file
```

## Developer Guide

This section is intended for developers who will maintain or extend this codebase.

### Architecture Overview

The application follows a modular design with clear separation of concerns:

1. **Program.cs**: Main orchestration layer that coordinates all components
2. **ConfigManager**: Handles configuration file I/O and default value management
3. **VideoProcessor**: Handles video file discovery and path operations
4. **ScreenshotExtractor**: Manages FFmpeg process execution for frame extraction
5. **GifCreator**: Handles GIF encoding using System.Drawing.Common

### Key Components

#### ConfigManager

-   **Location**: `ConfigManager.cs`
-   **Responsibility**: Manages the `auto-video-to-gif.config` JSON file
-   **Key Methods**:
    -   `LoadOrCreateConfig()`: Loads existing config or creates default config file
-   **Notes**: The config file is created automatically on first run with default values

#### VideoProcessor

-   **Location**: `VideoProcessor.cs`
-   **Responsibility**: Video file detection and path management
-   **Key Methods**:
    -   `FindVideoFiles(string directory)`: Scans directory for supported video formats
    -   `GetGifPath(string videoPath)`: Generates the corresponding GIF file path
    -   `GifExists(string videoPath)`: Checks if a GIF already exists for a video
-   **Supported Formats**: Defined in `VideoExtensions` array

#### ScreenshotExtractor

-   **Location**: `ScreenshotExtractor.cs`
-   **Responsibility**: FFmpeg integration for video processing
-   **Key Methods**:
    -   `FindFfmpeg(string? customPath)`: Locates FFmpeg executable
    -   `GetVideoDuration(string videoPath)`: Extracts video duration using FFmpeg
    -   `CalculateOptimalInterval(double videoDuration)`: Calculates optimal capture interval based on video duration
    -   `ExtractVideoClips(string videoPath, string tempFolder)`: Extracts video clips at calculated intervals
-   **FFmpeg Commands**:
    -   Duration detection: `ffmpeg -i "video" 2>&1`
    -   Video clip extraction: `ffmpeg -ss {start_time} -i "video" -t {duration} -vf "scale={width}:{height}" -c:v libx264 -preset fast -crf 23 -an -y "output.mp4"`
-   **Notes**: Requires FFmpeg to be installed and accessible

#### GifSegmentCreator

-   **Location**: `GifSegmentCreator.cs`
-   **Responsibility**: Converts video clips to animated GIF segments
-   **Key Methods**:
    -   `ConvertVideoClipToGif(string videoClipPath, string outputGifPath)`: Converts a single video clip to GIF
    -   `ConvertVideoClipsToGifSegments(List<string> videoClipPaths, string tempFolder)`: Converts multiple clips to GIF segments
-   **Implementation Details**:
    -   Uses FFmpeg with palette optimization for better quality and smaller file sizes
    -   Generates unique palette for each segment to avoid conflicts

#### GifCreator

-   **Location**: `GifCreator.cs`
-   **Responsibility**: Combines animated GIF segments into final GIF
-   **Key Methods**:
    -   `CreateGifFromAnimatedSegments(List<string> gifSegmentPaths, string outputPath, string ffmpegPath)`: Combines GIF segments into final animated GIF
    -   `AddLoopExtension(string gifPath)`: Adds NETSCAPE2.0 extension for infinite looping
-   **Implementation Details**:
    -   Uses FFmpeg filter_complex for concatenating animated GIF segments
    -   Uses batch processing for large numbers of segments to avoid command line length limits
    -   Automatically adds infinite loop extension

### Dependencies

-   **System.Drawing.Common** (v10.0.0): For GIF creation and image manipulation
-   **System.Text.Json** (v10.0.0): For configuration file parsing

### Building and Testing

```bash
# Build the project
dotnet build

# Run the application
dotnet run

# Build release version
dotnet build -c Release
```

### Building for Release Distribution

The application can be built in two ways for distribution:

#### Option 1: Single-File Executable (Recommended for Releases)

This creates a single portable `.exe` file that includes everything needed to run the application. This is the recommended approach for distributing releases.

**Build Command:**

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

**Output Location:**

```
AutoVideoToGif/bin/Release/net8.0/win-x64/publish/AutoVideoToGif.exe
```

**What to Publish:**

-   **File**: `AutoVideoToGif.exe` (approximately 65-70 MB)
-   **Location**: `bin/Release/net8.0/win-x64/publish/`
-   **Optional**: `AutoVideoToGif.pdb` (debug symbols, not required for end users)

**Advantages:**

-   ✅ Single file - just copy the `.exe` anywhere
-   ✅ Self-contained - no .NET runtime installation required
-   ✅ Portable - works on any Windows 10/11 64-bit machine
-   ✅ No DLL dependencies - everything bundled inside

**Trade-offs:**

-   ⚠️ Larger file size (~65 MB vs ~20 MB with separate files)
-   ⚠️ Slightly slower first startup (extracts files to temp directory)
-   ⚠️ Subsequent runs are normal speed

#### Option 2: Multi-File Distribution

This creates separate DLL files alongside the executable. Requires .NET 8.0 runtime to be installed on the target machine.

**Build Command:**

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false
```

**Output Location:**

```
AutoVideoToGif/bin/Release/net8.0/win-x64/publish/
```

**What to Publish:**

-   All files in the `publish/` folder:
    -   `AutoVideoToGif.exe`
    -   `AutoVideoToGif.dll`
    -   `AutoVideoToGif.runtimeconfig.json`
    -   `AutoVideoToGif.deps.json`
    -   All `System.*.dll` files
    -   The `runtimes/` folder

**Advantages:**

-   ✅ Smaller total size (~20 MB)
-   ✅ Faster startup time
-   ✅ Easier to update individual components

**Trade-offs:**

-   ⚠️ Multiple files to manage
-   ⚠️ Requires .NET 8.0 runtime installed (for framework-dependent builds)

### Creating a New Release

When preparing a new release:

1. **Build the single-file executable:**

    ```bash
    cd AutoVideoToGif
    dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
    ```

2. **Locate the release file:**

    - Path: `AutoVideoToGif/bin/Release/net8.0/win-x64/publish/AutoVideoToGif.exe`
    - File size: Approximately 65-70 MB

3. **Test the release:**

    - Copy `AutoVideoToGif.exe` to a test directory with sample videos
    - Run it and verify it works correctly
    - Test on a clean machine (without .NET SDK) if possible

4. **Package for distribution:**

    - Create a ZIP file containing:
        - `AutoVideoToGif.exe`
        - `README.md` (optional, for user documentation)
    - Name it something like: `AutoVideoToGif-v1.0.0-win-x64.zip`

5. **Release notes should include:**
    - System requirements (Windows 10/11 64-bit)
    - FFmpeg installation requirement
    - Instructions for first-time setup

### Testing

The project includes a `sample videos/` folder with test videos. To test:

1. Build the single-file executable (see "Building for Release Distribution" above)
2. Copy `AutoVideoToGif.exe` from `bin/Release/net8.0/win-x64/publish/` to the `sample videos/` directory
3. Run the application
4. Verify GIF files are created correctly

**Note**: When testing, ensure FFmpeg is installed and accessible (either in PATH or specified in the config file).

### Common Maintenance Tasks

#### Adding New Video Formats

Edit `VideoProcessor.cs` and add the extension to the `VideoExtensions` array:

```csharp
private static readonly string[] VideoExtensions =
{
    ".mp4", ".avi", ".mov", ".mkv", ".webm",
    ".flv", ".wmv", ".m4v", ".3gp", ".ogv",
    ".your-format"  // Add here
};
```

#### Modifying GIF Frame Delay

Edit `GifCreator.cs` and change the `FrameDelay` constant:

```csharp
private const int FrameDelay = 100; // Change this value (in hundredths of a second)
```

#### Changing Default Configuration Values

Edit `Models/AppConfig.cs` and modify the default property values:

```csharp
public int CaptureIntervalSeconds { get; set; } = 20; // Change default
public int GifWidth { get; set; } = 480; // Change default
public int GifHeight { get; set; } = 270; // Change default
```

#### Improving FFmpeg Detection

Modify the `FindFfmpeg` method in `ScreenshotExtractor.cs` to add additional search paths or detection logic.

### Error Handling

The application includes comprehensive error handling:

-   **Missing FFmpeg**: Throws `FileNotFoundException` with helpful message
-   **Invalid Videos**: Catches exceptions during processing and logs errors
-   **File I/O Errors**: Handles directory access and file creation errors
-   **GIF Creation Errors**: Wraps exceptions with context

All errors are collected in `ProcessingResult.Errors` and displayed in the summary report.

### Code Style and Conventions

-   Uses C# nullable reference types (`Nullable` enabled)
-   Uses implicit usings (C# 10+)
-   Follows standard C# naming conventions
-   Error messages are user-friendly and actionable

### Future Enhancements

As mentioned in the original plan, future enhancements could include:

-   **Animated Snippets**: Instead of still images, generate short animated video snippets (e.g., 5-second clips) for each interval
-   **Custom Frame Delays**: Make frame delay configurable
-   **Quality Settings**: Add GIF quality/compression options
-   **Parallel Processing**: Process multiple videos concurrently
-   **Progress Bar**: Add a visual progress bar for long-running operations
-   **Logging**: Add file-based logging for debugging

### Troubleshooting

#### FFmpeg Not Found

**Error**: "FFmpeg not found. Please install FFmpeg..."

**Solution**:

1. Install FFmpeg from [ffmpeg.org](https://ffmpeg.org/download.html)
2. Add FFmpeg to your system PATH, OR
3. Specify the full path in `auto-video-to-gif.config`:
    ```json
    {
        "FfmpegPath": "C:\\Path\\To\\ffmpeg.exe"
    }
    ```

#### GIF Files Not Created

**Possible Causes**:

-   FFmpeg extraction failed (check error messages)
-   Insufficient disk space
-   File permissions issue

**Solution**: Check the error messages in the summary report for specific details.

#### Poor GIF Quality

**Solution**: Adjust `GifWidth` and `GifHeight` in the configuration file. Higher resolution = better quality but larger file size.

#### Processing Takes Too Long

**Solution**: Increase `CaptureIntervalSeconds` to extract fewer screenshots, reducing processing time.

### Contributing

When modifying this codebase:

1. Maintain the existing architecture and separation of concerns
2. Add error handling for new operations
3. Update this README if adding new features or changing behavior
4. Test with the sample videos before committing changes
5. Ensure FFmpeg compatibility is maintained

## License

This project is provided as-is for educational and development purposes.

## Support

For issues or questions:

1. Check the Troubleshooting section above
2. Review error messages in the application output
3. Verify FFmpeg installation and configuration
