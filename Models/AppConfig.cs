namespace AutoVideoToGif.Models;

public class AppConfig
{
    public int GifWidth { get; set; } = 480;
    public int GifHeight { get; set; } = 270;
    public int SnippetDurationSeconds { get; set; } = 1;
    public string? FfmpegPath { get; set; }
}

