// Shared Skia helpers for the Android image engines (SkiaImageConverter, SkiaPdfConverter, SkiaSvgConverter).
// SkiaSharp ships with Avalonia on Android and replaces the ImageMagick work the desktop build does.

using Filee.Core.Presets;
using SkiaSharp;

namespace Filee.Android;

internal static class SkiaSupport
{
    public static SKBitmap? Decode(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var codec = SKCodec.Create(stream);
            if (codec is null)
                return null;
            return SKBitmap.Decode(codec);
        }
        catch
        {
            return null;
        }
    }

    public static SKBitmap Prepare(SKBitmap source, ImageOptions options)
    {
        var current = source;
        var resized = Resize(source, options);
        if (!ReferenceEquals(resized, source))
            current = resized;

        if (options.Grayscale)
        {
            var gray = Grayscale(current);
            if (!ReferenceEquals(gray, current))
                current = gray;
        }
        return current;
    }

    private static SKBitmap Resize(SKBitmap bitmap, ImageOptions options)
    {
        var (targetW, targetH) = options.Resize switch
        {
            ResizeMode.Percent when options.ResizePercent > 0 =>
                (Math.Max(1, bitmap.Width * options.ResizePercent / 100), Math.Max(1, bitmap.Height * options.ResizePercent / 100)),
            ResizeMode.LongEdge when options.LongEdge > 0 && Math.Max(bitmap.Width, bitmap.Height) > options.LongEdge =>
                ScaleTo(bitmap, (double)options.LongEdge / Math.Max(bitmap.Width, bitmap.Height)),
            ResizeMode.Width when options.Width > 0 && bitmap.Width > options.Width =>
                ScaleTo(bitmap, (double)options.Width / bitmap.Width),
            _ => (bitmap.Width, bitmap.Height),
        };
        if (targetW == bitmap.Width && targetH == bitmap.Height)
            return bitmap;
        return bitmap.Resize(new SKImageInfo(targetW, targetH, bitmap.ColorType, bitmap.AlphaType),
            new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)) ?? bitmap;
    }

    private static (int, int) ScaleTo(SKBitmap bitmap, double factor)
    {
        factor = Math.Min(factor, 1.0);
        return (Math.Max(1, (int)Math.Round(bitmap.Width * factor)), Math.Max(1, (int)Math.Round(bitmap.Height * factor)));
    }

    private static SKBitmap Grayscale(SKBitmap bitmap)
    {
        var result = new SKBitmap(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, bitmap.AlphaType);
        using var canvas = new SKCanvas(result);
        using var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(GrayMatrix) };
        canvas.DrawBitmap(bitmap, 0, 0, paint);
        return result;
    }

    private static readonly float[] GrayMatrix =
    [
        0.2126f, 0.7152f, 0.0722f, 0, 0,
        0.2126f, 0.7152f, 0.0722f, 0, 0,
        0.2126f, 0.7152f, 0.0722f, 0, 0,
        0, 0, 0, 1, 0,
    ];

    public static SKBitmap FlattenForJpeg(SKBitmap bitmap)
    {
        if (bitmap.AlphaType == SKAlphaType.Opaque)
            return bitmap;
        var flattened = new SKBitmap(bitmap.Width, bitmap.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using var canvas = new SKCanvas(flattened);
        canvas.Clear(SKColors.White);
        canvas.DrawBitmap(bitmap, 0, 0);
        return flattened;
    }

    /// <summary>Encodes a bitmap as png, jpg, webp or bmp and writes it to <paramref name="path"/>.</summary>
    public static void Encode(SKBitmap bitmap, string format, int quality, string path)
    {
        if (format == "bmp")
        {
            using var fs = File.Create(path);
            WriteBmp(bitmap, fs);
            return;
        }
        var skFormat = format switch
        {
            "png" => SKEncodedImageFormat.Png,
            "jpg" => SKEncodedImageFormat.Jpeg,
            "webp" => SKEncodedImageFormat.Webp,
            _ => throw new NotSupportedException(format),
        };
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(skFormat, Math.Clamp(quality, 1, 100)) ?? throw new InvalidOperationException("Encode failed");
        using var file = File.Create(path);
        data.SaveTo(file);
    }

    /// <summary>Encodes a bitmap to bytes (used to embed pictures in PDF).</summary>
    public static byte[]? EncodeToBytes(SKBitmap bitmap, SKEncodedImageFormat format, int quality)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, Math.Clamp(quality, 1, 100));
        return data?.ToArray();
    }

    private static void WriteBmp(SKBitmap bitmap, Stream target)
    {
        var w = bitmap.Width;
        var h = bitmap.Height;
        var rowSize = (w * 3 + 3) & ~3;
        var dataSize = rowSize * h;
        var header = new byte[54];
        header[0] = (byte)'B';
        header[1] = (byte)'M';
        WriteInt(header, 2, 54 + dataSize);
        WriteInt(header, 10, 54);
        WriteInt(header, 14, 40);
        WriteInt(header, 18, w);
        WriteInt(header, 22, h);
        header[26] = 1;
        header[28] = 24;
        WriteInt(header, 34, dataSize);
        target.Write(header);
        var row = new byte[rowSize];
        using var pixmap = bitmap.PeekPixels();
        for (var y = h - 1; y >= 0; y--)
        {
            Array.Clear(row);
            for (var x = 0; x < w; x++)
            {
                var c = pixmap is not null ? pixmap.GetPixelColor(x, y) : bitmap.GetPixel(x, y);
                row[x * 3] = c.Blue;
                row[x * 3 + 1] = c.Green;
                row[x * 3 + 2] = c.Red;
            }
            target.Write(row);
        }
    }

    private static void WriteInt(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)value;
        buffer[offset + 1] = (byte)(value >> 8);
        buffer[offset + 2] = (byte)(value >> 16);
        buffer[offset + 3] = (byte)(value >> 24);
    }
}
