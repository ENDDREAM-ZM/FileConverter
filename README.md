<p align="center">
  <img src="docs/media/app-icon.png" width="96" alt="File Converter icon">
</p>

<p align="center">
  <b>File Converter</b><br>
  <b>A free, open-source file converter for Android.</b><br>
  Convert 270+ formats offline — images, PDF, Word, Excel, PowerPoint, HWP, e-books and more. Nothing is uploaded.
</p>

<p align="center">
  <b>English</b> ·
  <a href="docs/readme/README.zh-CN.md">简体中文</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Android-10%20%7C%2016-3C3489" alt="Android 10 | 16">
  <img src="https://img.shields.io/badge/version-1.0.0%20(280)-3C3489" alt="Version 1.0.0 (280)">
  <img src="https://img.shields.io/badge/license-MIT-6A62C9" alt="MIT license">
</p>

<table>
  <tr>
    <td width="33%" valign="top">
      <b>Everything on your device</b><br>
      Nothing is uploaded. Filee works offline and saves the result in <code>Downloads/File Converter</code>.
    </td>
    <td width="33%" valign="top">
      <b>Engines included</b><br>
      GraphicsMagick, SkiaSharp, PDFium, PDFsharp, PdfPig and Filee's own built-in readers and writers — no extra apps needed.
    </td>
    <td width="33%" valign="top">
      <b>Two themes</b><br>
      Material Design 3 and Liquid Glass, switchable in Settings.
    </td>
  </tr>
</table>

## Features

- Pick files with the system file picker, or share files to File Converter from a file manager.
- Target formats are filtered by the source type, matching Filee's supported-formats table (images offer image formats + PDF, PDF offers documents/images/text/e-books/slides, and so on).
- Offline conversion on the phone; results are saved to **Downloads/File Converter**, ready to open or share.
- Image quality, resize, grayscale, rotate and flip.
- **MD3** and **Liquid Glass** UI themes.

## Supported formats (Android build)

| Source formats | Target formats |
|---|---|
| **Images**: JPG, PNG, WEBP, AVIF, TIFF, BMP, GIF, ICO, ICNS, JPEG XL, JPEG 2000, PSD/PSB, TGA, PPM, HEIC, QOI, DDS, PCX, MNG, CUR, GIMP XCF, camera RAW, DICOM, OpenEXR, HDR, FITS, JPEG XR, iPhone Live Photo (read only) | PNG, JPG, WEBP, TIFF, BMP, GIF, JPEG XL, JPEG 2000, TGA, PPM, PAM, SGI, Sun Raster, PCX, XBM, XPM, WBMP, MIFF, DPX, FITS, MNG, DDS…, PDF, PS, EPS; resize, grayscale |
| **Vector** SVG, SVGZ, AI, EPS, PS | PDF (vector), PNG and other images, SVG ↔ SVGZ, SVG → DXF |
| **PDF** | DOCX, HWPX, TXT, MD, HTML, PNG, JPG, WEBP, BMP, TIFF, GIF, JPEG XL…, CBZ, PPTX, XLSX, ODS, CSV, EPUB, KEPUB, FB2 |
| **Documents** DOCX, DOCM, DOTX, DOTM, TXT, Markdown, HTML, MHTML, EML, Outlook MSG, OFD, EPUB, MOBI, FB2… | DOCX/DOCM/DOTX/DOTM, HWPX, EPUB, KEPUB, FB2, HTMLZ, TXTZ, TXT, MD, HTML, XLSX, ODS, CSV, CBZ |
| **Spreadsheets** XLSX, XLSM, XLTX, XLS, XLT, ODS, CSV, TSV, OMV, FODS | XLSX, XLSM, XLTX, ODS, CSV, TSV, JSON, YAML, TOML, XML, vCard/iCalendar, HWPX, HTML |
| **Presentations** PPTX, PPTM, POTX, POTM, PPSX, PPSM | PPTX/PPTM/POTX/POTM/PPSX/PPSM, DOCX, HWPX, TXT, MD, HTML |
| **HWP** HWPX | HWPX, DOCX/DOCM/DOTX/DOTM, TXT, MD, HTML |
| **Text** TXT, Markdown, HTML, MHTML, reStructuredText, LaTeX, Org, AsciiDoc, MediaWiki, DocBook, Jupyter, Textile, man, OPML | TXT, DOCX/DOCM/DOTX/DOTM, HWPX, EPUB, KEPUB, FB2, HTMLZ, TXTZ, HTML |
| **E-books** EPUB, KEPUB, MOBI, AZW3, AZW, AWZ4, FB2, CBZ, CBR, CB7, CBT, CBC, HTMLZ, TXTZ | EPUB, KEPUB, FB2, HTMLZ, TXTZ, DOCX/DOCM/DOTX/DOTM, TXT, MD, HTML, HWPX |
| **Subtitles** SRT, ASS/SSA, WebVTT, SAMI, LRC, TTML, MicroDVD, SCC | Each other (UTF-8) |
| **Data** JSON, JSON Lines, YAML, TOML, XML, vCard, iCalendar | Each other, CSV, XLSX |
| **Fonts** TTF, OTF, WOFF, WOFF2, EOT | Each other, FON → one file per size |
| **Geospatial** Shapefile, GeoJSON, KML, KMZ, GPX, RTZ, Garmin FIT, OSM | Each other, CSV, XLSX, JSON |

Not available in the Android build: video and audio (FFmpeg), archives (7-Zip), HWP (rhwp/Unhwp), Office → PDF (LibreOffice), PDF merge/split/compress, CAD, 3D models, image → SVG tracing, HEIC/AVIF writing.

## Install

Download the APK from the [Releases](https://github.com/ENDDREAM-ZM/FileConverter/releases/latest) page (arm64, Android 10+).

## Screenshots

<p align="center">
  <img src="docs/media/screen-convert.png" width="280" alt="Convert">
  <img src="docs/media/screen-settings.png" width="280" alt="Settings">
</p>

## Source and building

The full source is in this repository:

- `src/Filee.Android` — the Android app (Avalonia.Android): UI, SAF file picker and share intents, storage, Skia image/PDF/SVG converters and the GraphicsMagick CLI engine
- `src/Filee.Core`, `src/Filee.Engines` — conversion core and engines shared with Filee 2.8.0 (MIT)
- `src/Filee.App`, `src/Filee.Cli`, `src/Filee.Platform.*`, `src/Filee.Setup`, `tests` — the desktop projects and tests from Filee, kept for reference
- `src/Filee.Android/native/arm64-v8a` — GraphicsMagick 1.3.50 and its dependencies (Termux arm64 builds), renamed to `lib*.so` with an `$ORIGIN` rpath; `libx265` was removed (HEIC encoding is not used)

Build:

```bash
dotnet workload install android
export ANDROID_HOME=/path/to/android-sdk
./build-android.sh
```

Needs the .NET 10 SDK, Android SDK platform 36 with build-tools 37.0.0 and JDK 21. For a release signature set `FC_KEYSTORE`, `FC_ALIAS` and `FC_PASSWORD` (see the script).

Notes: ImageMagick has no Android build, so the Android app uses the bundled GraphicsMagick plus SkiaSharp, PDFium and Svg.Skia instead of Magick.NET. Optional desktop engines (FFmpeg, LibreOffice, Pandoc, Ghostscript, calibre, 7-Zip) are not available on Android.

## Credits

Based on [Filee](https://github.com/KnifeLemon/Filee) 2.8.0 (MIT) by KnifeLemon. The Android build bundles GraphicsMagick (MIT), SkiaSharp (MIT), HarfBuzzSharp (MIT), Svg.Skia (MIT), PDFtoImage (MIT), PDFium (BSD-3-Clause / Apache-2.0), PDFsharp (MIT), PdfPig (Apache-2.0), Markdig (BSD-2-Clause), SharpCompress (MIT) and other open-source components listed in the app under **Settings → Open source licenses**.

## License

MIT License. See the original [Filee](https://github.com/KnifeLemon/Filee) project for details.
