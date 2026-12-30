// Android PDF conversions without ImageMagick:
//   images -> PDF   with Skia's PDF document
//   PDF -> PNG/JPG/WEBP   with PDFium (PDFtoImage) rendering + Skia encoding

using Filee.Core.Conversion;
using Filee.Core.Presets;
using SkiaSharp;

namespace Filee.Android;

public sealed class SkiaPdfConverter : IConverter
{
    private static readonly string[] ImageSources = ["png", "jpg", "webp", "bmp", "gif", "ico"];
    private static readonly string[] PdfTargets = ["png", "jpg", "webp", "bmp"];

    public string Id => "skia-pdf";
    public string DisplayName => "Skia PDF (built-in)";
    public int MaxParallelism => 0;

    public IReadOnlyList<ConversionEdge> Edges { get; } =
    [
        .. ImageSources.Select(s => new ConversionEdge(s, "pdf", 8)),
        .. PdfTargets.Select(t => new ConversionEdge("pdf", t, 6)),
    ];

    public EngineStatus GetStatus() => EngineStatus.Available(version: "SkiaSharp / PDFium");

    public async Task<IReadOnlyList<string>> ConvertAsync(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(0.1);
        var written = step.From == "pdf"
            ? await Task.Run(() => FromPdf(step, progress, cancellationToken), cancellationToken)
            : await Task.Run(() => ToPdf(step, progress, cancellationToken), cancellationToken);
        progress?.Report(1);
        return written;
    }

    private static IReadOnlyList<string> ToPdf(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var bitmap = SkiaSupport.Decode(step.InputPath) ?? throw new InvalidOperationException("Unsupported image");
        using var prepared = SkiaSupport.Prepare(bitmap, step.Preset.Image);
        var output = step.Output.Allocate("pdf");
        if (output is null)
            return [];

        // Page size follows the picture at its DPI (72 when none is set), as a picture viewer shows it.
        var dpi = step.Preset.Image.Dpi is { } d && d >= 36 ? d : 72;
        var pageW = Math.Max(1f, prepared.Width * 72f / dpi);
        var pageH = Math.Max(1f, prepared.Height * 72f / dpi);

        using var fs = File.Create(output);
        using (var document = SKDocument.CreatePdf(fs))
        {
            using (var canvas = document.BeginPage(pageW, pageH))
            {
                using var paint = new SKPaint();
                canvas.DrawRect(0, 0, pageW, pageH, new SKPaint { Color = SKColors.White });
                canvas.DrawBitmap(prepared, new SKRect(0, 0, pageW, pageH));
            }
            document.EndPage();
            document.Close();
        }
        progress?.Report(1);
        return [output];
    }

    private static IReadOnlyList<string> FromPdf(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var fs = File.OpenRead(step.InputPath);
        var pageCount = PDFtoImage.Conversion.GetPageCount(fs, true, null);
        fs.Position = 0;
        if (pageCount <= 0)
            throw new InvalidOperationException("The PDF has no pages");

        var dpi = Math.Clamp(step.Preset.Pdf.RenderDpi, 36, 1200);
        var written = new List<string>();
        for (var page = 0; page < pageCount; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            fs.Position = 0;
            using var bitmap = PDFtoImage.Conversion.ToImage(fs, page, true, null, new PDFtoImage.RenderOptions { Dpi = dpi })
                ?? throw new InvalidOperationException($"Page {page + 1} could not be rendered");
            using var prepared = SkiaSupport.Prepare(bitmap, step.Preset.Image);
            var suffix = pageCount > 1 ? $"_p{page + 1}" : null;
            var output = step.Output.Allocate(step.To, suffix);
            if (output is null)
                continue;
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
            written.Add(output);
            progress?.Report((page + 1.0) / pageCount);
        }
        return written;
    }
}
