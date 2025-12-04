namespace AutoVideoToGif;

public class VideoProcessor
{
    private static readonly string[] VideoExtensions =
    {
        ".mp4", ".avi", ".mov", ".mkv", ".webm",
        ".flv", ".wmv", ".m4v", ".3gp", ".ogv"
    };

    public List<string> FindVideoFiles(string directory)
    {
        var videoFiles = new List<string>();

        if (!Directory.Exists(directory))
        {
            return videoFiles;
        }

        try
        {
            // Scan recursively through all subdirectories
            var files = Directory.GetFiles(directory, "*.*", SearchOption.AllDirectories);

            foreach (var file in files)
            {
                var extension = Path.GetExtension(file).ToLowerInvariant();
                if (VideoExtensions.Contains(extension))
                {
                    videoFiles.Add(file);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error scanning directory: {ex.Message}");
        }

        return videoFiles;
    }

    public string GetGifPath(string videoPath)
    {
        var directory = Path.GetDirectoryName(videoPath);
        var fileNameWithoutExtension = Path.GetFileNameWithoutExtension(videoPath);
        return Path.Combine(directory ?? "", $"{fileNameWithoutExtension}.gif");
    }

    public bool GifExists(string videoPath)
    {
        var gifPath = GetGifPath(videoPath);
        return File.Exists(gifPath);
    }
}

