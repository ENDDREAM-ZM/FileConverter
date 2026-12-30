// SkiaSharp replacements for the few ImageMagick calls the document writers make. Android has no ImageMagick
// native library, so pictures inside documents (DOCX/HWPX/EPUB/Markdown) are read and converted with Skia here.

using SkiaSharp;
using Svg.Skia;

namespace Filee.Engines.Magick;

internal static class AndroidImages
{
    /// <summary>Test hook: host tests set this to exercise the Skia picture paths.</summary>
    internal static bool ForceEnabled { get; set; }

    public static bool Enabled => ForceEnabled || OperatingSystem.IsAndroid() || Environment.GetEnvironmentVariable("FILEE_ANDROID_IMAGES") == "1";

    public static (int Width, int Height)? Size(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var codec = SKCodec.Create(stream);
            if (codec is null)
                return null;
            var info = codec.Info;
            return info.Width > 0 && info.Height > 0 ? (info.Width, info.Height) : null;
        }
        catch
        {
            return null;
        }
    }

    public static (int Width, int Height)? Size(byte[] data)
    {
        try
        {
            using var stream = new MemoryStream(data, writable: false);
            using var codec = SKCodec.Create(stream);
            if (codec is null)
                return null;
            var info = codec.Info;
            return info.Width > 0 && info.Height > 0 ? (info.Width, info.Height) : null;
        }
        catch
        {
            return null;
        }
    }

    private static SKBitmap? Decode(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var codec = SKCodec.Create(stream);
            return codec is null ? null : SKBitmap.Decode(codec);
        }
        catch
        {
            return null;
        }
    }

    private static bool Encode(SKBitmap bitmap, bool jpeg, Stream target)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(jpeg ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, jpeg ? 90 : 100);
        if (data is null)
            return false;
        data.SaveTo(target);
        return true;
    }

    /// <summary>PicturePng.Write: decodes any picture and writes PNG; a grey 1x1 placeholder when it can't be read.</summary>
    public static bool WritePng(string path, Stream target, bool placeholderOnFailure)
    {
        try
        {
            using var bitmap = Decode(path);
            if (bitmap is not null && Encode(bitmap, jpeg: false, target))
                return true;
        }
        catch
        {
        }
        if (placeholderOnFailure)
        {
            using var placeholder = new SKBitmap(1, 1);
            placeholder.Erase(new SKColor(0xE6, 0xE6, 0xE6));
            Encode(placeholder, jpeg: false, target);
        }
        return false;
    }

    /// <summary>Book.CommonImage: JPEG/PNG (and GIF/SVG when allowed) stay; others become JPEG or PNG.</summary>
    public static (string File, string MediaType)? ToCommonImage(string path, string folder, bool gifAndSvg)
    {
        var mediaType = ImageMediaType(path);
        if (mediaType is "image/jpeg" or "image/png" || gifAndSvg && mediaType is "image/gif" or "image/svg+xml")
            return (path, mediaType);
        if (mediaType is null)
            return null;
        try
        {
            using var bitmap = Decode(path);
            if (bitmap is null)
                return null;
            var jpeg = bitmap.AlphaType == SKAlphaType.Opaque && mediaType is "image/webp" or "image/avif" or "image/jxl" or "image/tiff";
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, $"{Guid.NewGuid():N}.{(jpeg ? "jpg" : "png")}");
            using (var output = File.Create(file))
            {
                if (!Encode(bitmap, jpeg, output))
                    return null;
            }
            return (file, jpeg ? "image/jpeg" : "image/png");
        }
        catch
        {
            return null;
        }
    }

    /// <summary>HtmlReader.UsableImage: SVG/SVGZ rendered to PNG with Svg.Skia; other formats checked with Skia.</summary>
    public static string? SvgToPng(string path, string mediaFolder)
    {
        try
        {
            using var svg = new SKSvg();
            var picture = svg.Load(path);
            if (picture is null)
                return null;
            var bounds = picture.CullRect;
            var width = Math.Max(1, (int)Math.Ceiling(bounds.Width));
            var height = Math.Max(1, (int)Math.Ceiling(bounds.Height));
            using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(bitmap))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Translate(-bounds.Left, -bounds.Top);
                canvas.DrawPicture(picture);
            }
            Directory.CreateDirectory(mediaFolder);
            var png = Path.Combine(mediaFolder, $"{Path.GetFileNameWithoutExtension(path)}-{Guid.NewGuid():N}.png");
            using var output = File.Create(png);
            return Encode(bitmap, jpeg: false, output) ? png : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? ImageMediaType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" or ".jpe" or ".jfif" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".svg" or ".svgz" => "image/svg+xml",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".tif" or ".tiff" => "image/tiff",
        ".avif" => "image/avif",
        ".jxl" => "image/jxl",
        ".heic" or ".heif" or ".hif" => "image/heic",
        _ => null,
    };
}
