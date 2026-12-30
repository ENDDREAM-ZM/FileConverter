// Android image converter. Filee's desktop builds use ImageMagick (Magick.NET), whose native library is not
// available for Android (bionic). SkiaSharp ships with Avalonia on Android, so the common raster conversions
// are done here with Skia instead.

using Filee.Core.Conversion;
using Filee.Core.Presets;
using SkiaSharp;

namespace Filee.Android;

/// <summary>Raster image conversion backed by SkiaSharp (Android).</summary>
public sealed class SkiaImageConverter : IConverter
{
    private static readonly string[] Sources = ["png", "jpg", "webp", "bmp", "gif", "ico"];
    private static readonly string[] Targets = ["png", "jpg", "webp", "bmp"];

    public string Id => "skia";
    public string DisplayName => "Skia (built-in)";
    public int MaxParallelism => 0;

    public IReadOnlyList<ConversionEdge> Edges { get; } = BuildEdges();

    private static ConversionEdge[] BuildEdges()
    {
        var edges = new List<ConversionEdge>();
        foreach (var from in Sources)
            foreach (var to in Targets)
                edges.Add(new ConversionEdge(from, to, 5));
        return [.. edges];
    }

    public EngineStatus GetStatus() => EngineStatus.Available(version: "SkiaSharp");

    public async Task<IReadOnlyList<string>> ConvertAsync(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(0.1);
        var output = step.Output.Allocate(step.To);
        if (output is null)
            return [];

        await Task.Run(() => ConvertCore(step, output, progress, cancellationToken), cancellationToken);
        progress?.Report(1);
        return [output];
    }

    private static void ConvertCore(ConversionStep step, string output, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var stream = File.OpenRead(step.InputPath);
        using var codec = SKCodec.Create(stream) ?? throw new InvalidOperationException("Unsupported image");
        using var decoded = SKBitmap.Decode(codec) ?? throw new InvalidOperationException("Unsupported image");
        progress?.Report(0.4);
        cancellationToken.ThrowIfCancellationRequested();

        using var oriented = ApplyOrientation(decoded, codec.EncodedOrigin);
        using var prepared = SkiaSupport.Prepare(oriented, step.Preset.Image);
        progress?.Report(0.7);

        SKBitmap toEncode = prepared;
        SKBitmap? flattened = null;
        try
        {
            if (step.To == "jpg")
            {
                flattened = SkiaSupport.FlattenForJpeg(prepared);
                toEncode = flattened;
            }
            SkiaSupport.Encode(toEncode, step.To, step.Preset.Image.Quality, output);
        }
        finally
        {
            if (flattened is not null && !ReferenceEquals(flattened, prepared))
                flattened.Dispose();
        }
    }

    private static SKBitmap ApplyOrientation(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
            return bitmap.Copy();

        var swap = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var w = swap ? bitmap.Height : bitmap.Width;
        var h = swap ? bitmap.Width : bitmap.Height;
        var result = new SKBitmap(w, h, bitmap.ColorType, bitmap.AlphaType);
        using var canvas = new SKCanvas(result);
        var w0 = bitmap.Width;
        var h0 = bitmap.Height;
        var m = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w0, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w0, 0, -1, h0, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h0, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h0, -1, 0, w0, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w0, 0, 0, 1),
            _ => SKMatrix.CreateIdentity(),
        };
        canvas.SetMatrix(m);
        canvas.DrawBitmap(bitmap, 0, 0);
        return result;
    }
}
