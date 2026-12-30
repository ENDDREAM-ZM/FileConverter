// GraphicsMagick image engine for Android (Termux's arm64 build, bundled in the APK). It covers the raster
// formats SkiaSharp cannot encode (TIFF, GIF, TGA, PCX, JPEG 2000, JPEG XL, PPM, DPX, ...), reads HEIC/AVIF/JXL,
// and writes PDF/PS/EPS. The common PNG/JPG/WEBP paths still go through SkiaImageConverter (cheaper).

using Filee.Core.Conversion;
using Filee.Core.Presets;

namespace Filee.Android;

public sealed class GmImageConverter : IConverter
{
    private static readonly string[] Readable =
    [
        "png", "jpg", "webp", "avif", "heic", "jxl", "jp2", "tiff", "bmp", "gif", "ico", "cur", "tga", "ppm",
        "pcx", "xcf", "dcm", "dpx", "fits", "mng", "pam", "sgi", "ras", "xbm", "xpm", "wbmp", "miff", "pcd",
    ];

    private static readonly string[] Writable =
    [
        "png", "jpg", "webp", "jxl", "jp2", "tiff", "bmp", "gif", "tga", "ppm", "pcx", "dpx", "fits", "mng",
        "pam", "sgi", "ras", "xbm", "xpm", "wbmp", "miff", "pcd", "pdf", "ps", "eps",
    ];

    private static readonly HashSet<string> MultiFrameSources = new(StringComparer.OrdinalIgnoreCase)
    {
        "gif", "mng", "tiff", "dpx", "fits", "ico", "cur",
    };

    public string Id => "graphicsmagick";
    public string DisplayName => "GraphicsMagick (Android)";
    public int MaxParallelism => 2;

    public IReadOnlyList<ConversionEdge> Edges { get; } = BuildEdges();

    private static ConversionEdge[] BuildEdges()
    {
        var edges = new List<ConversionEdge>();
        foreach (var from in Readable)
        {
            foreach (var to in Writable)
            {
                var cost = to is "pdf" or "ps" or "eps" ? 12 : 6;
                edges.Add(new ConversionEdge(from, to, cost));
            }
        }
        return [.. edges];
    }

    public EngineStatus GetStatus() => GmTool.Available
        ? EngineStatus.Available(version: "GraphicsMagick 1.3.50")
        : EngineStatus.Unavailable("engine.reason.not_installed");

    public async Task<IReadOnlyList<string>> ConvertAsync(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(0.1);
        var output = step.Output.Allocate(step.To);
        if (output is null)
            return [];
        var arguments = BuildArguments(step, output);
        var (exit, text) = await GmTool.RunAsync(step.WorkDirectory, arguments, cancellationToken);
        if (exit != 0 || !File.Exists(output))
            throw new ConversionRefusedException("error.conversion_failed", Summarize(text, exit));
        progress?.Report(1);
        return [output];
    }

    internal static List<string> BuildArguments(ConversionStep step, string output)
    {
        var arguments = new List<string> { "convert" };
        var input = step.InputPath;
        if (MultiFrameSources.Contains(step.From) && step.To is not ("gif" or "mng"))
            input += "[0]";
        arguments.Add(input);

        var image = step.Preset.Image;
        if (step.To is "jpg" or "webp" or "jxl")
        {
            arguments.Add("-quality");
            arguments.Add(Math.Clamp(image.Quality, 1, 100).ToString());
        }
        switch (image.Resize)
        {
            case ResizeMode.Percent when image.ResizePercent > 0:
                arguments.Add("-resize");
                arguments.Add($"{image.ResizePercent}%");
                break;
            case ResizeMode.LongEdge when image.LongEdge > 0:
                arguments.Add("-resize");
                arguments.Add($"{image.LongEdge}x{image.LongEdge}>");
                break;
            case ResizeMode.Width when image.Width > 0:
                arguments.Add("-resize");
                arguments.Add($"{image.Width}x");
                break;
        }
        if (image.Grayscale)
        {
            arguments.Add("-colorspace");
            arguments.Add("GRAY");
        }
        switch (image.Rotation)
        {
            case ImageRotation.Right90: arguments.Add("-rotate"); arguments.Add("90"); break;
            case ImageRotation.Left90: arguments.Add("-rotate"); arguments.Add("270"); break;
            case ImageRotation.Rotate180: arguments.Add("-rotate"); arguments.Add("180"); break;
        }
        if (image.Flip == ImageFlip.Horizontal)
            arguments.Add("-flop");
        else if (image.Flip == ImageFlip.Vertical)
            arguments.Add("-flip");
        arguments.Add(output);
        return arguments;
    }

    private static string Summarize(string text, int exit)
    {
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Where(l => !l.StartsWith("linker:", StringComparison.OrdinalIgnoreCase) && !l.StartsWith("WARNING: linker:", StringComparison.OrdinalIgnoreCase))
            .ToList();
        var line = lines.FirstOrDefault(l => l.Contains("error", StringComparison.OrdinalIgnoreCase))
            ?? lines.FirstOrDefault()
            ?? $"exit {exit}";
        return line.Length > 200 ? line[..200] : line;
    }
}
