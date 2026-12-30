// SVG / SVGZ -> PNG/JPG/WEBP/BMP rendered with Svg.Skia + SkiaSharp (no ImageMagick on Android).

using Filee.Core.Conversion;
using SkiaSharp;
using Svg.Skia;

namespace Filee.Android;

public sealed class SkiaSvgConverter : IConverter
{
    private static readonly string[] Sources = ["svg", "svgz"];
    private static readonly string[] Targets = ["png", "jpg", "webp", "bmp"];

    public string Id => "skia-svg";
    public string DisplayName => "SVG render (Svg.Skia)";
    public int MaxParallelism => 0;

    public IReadOnlyList<ConversionEdge> Edges { get; } =
    [
        .. Sources.SelectMany(s => Targets.Select(t => new ConversionEdge(s, t, 5))),
    ];

    public EngineStatus GetStatus() => EngineStatus.Available(version: "Svg.Skia");

    public async Task<IReadOnlyList<string>> ConvertAsync(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(0.1);
        var output = step.Output.Allocate(step.To);
        if (output is null)
            return [];

        await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var svg = new SKSvg();
            var picture = svg.Load(step.InputPath) ?? throw new InvalidOperationException("Unsupported SVG");
            var bounds = picture.CullRect;
            var w = Math.Max(1, (int)Math.Ceiling(bounds.Width));
            var h = Math.Max(1, (int)Math.Ceiling(bounds.Height));
            using var bitmap = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Translate(-bounds.Left, -bounds.Top);
                canvas.DrawPicture(picture);
            }
            using var prepared = SkiaSupport.Prepare(bitmap, step.Preset.Image);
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
        }, cancellationToken);
        progress?.Report(1);
        return [output];
    }
}
