namespace AutoVideoToGif.Models;

public class ProcessingResult
{
    public int VideosFound { get; set; }
    public int GifsCreated { get; set; }
    public int GifsSkipped { get; set; }
    public List<string> Errors { get; set; } = new();
}

