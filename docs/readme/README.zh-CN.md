<p align="center">
  <b>File Converter</b><br>
  <b>免费开源的 Android 文件转换器。</b><br>
  270+ 格式离线转换——图片、PDF、Word、Excel、PowerPoint、HWP、电子书等。全部在本机处理，不上传。
</p>

<p align="center">
  <a href="../../README.md">English</a> ·
  <b>简体中文</b>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Android-10%20%7C%2016-3C3489" alt="Android 10 | 16">
  <img src="https://img.shields.io/badge/version-1.0.0%20(280)-3C3489" alt="Version 1.0.0 (280)">
  <img src="https://img.shields.io/badge/license-MIT-6A62C9" alt="MIT license">
</p>

<table>
  <tr>
    <td width="33%" valign="top">
      <b>全程在本机</b><br>
      不上传文件。离线转换，结果保存到 <code>下载/File Converter</code>。
    </td>
    <td width="33%" valign="top">
      <b>内置引擎</b><br>
      已包含 GraphicsMagick、SkiaSharp、PDFium、PDFsharp、PdfPig 以及 Filee 自带的读写引擎，无需安装其他软件。
    </td>
    <td width="33%" valign="top">
      <b>两套主题</b><br>
      Material Design 3 与 Liquid Glass，可在设置页切换。
    </td>
  </tr>
</table>

## 功能

- 系统文件选择器多选文件，或从文件管理器“分享”到 File Converter。
- 目标格式按项目支持格式表的源类型筛选（图片 → 图片格式 + PDF，PDF → 文档/图片/文本/电子书/幻灯片……）。
- 本机离线转换；结果保存到 **下载/File Converter**，可直接打开或分享。
- 图片质量、缩放、灰度、旋转与翻转。
- **MD3** 与 **Liquid Glass** 两套界面主题。

## 支持格式（Android 版）

| 源格式 | 目标格式 |
|---|---|
| **图片** JPG、PNG、WEBP、AVIF、TIFF、BMP、GIF、ICO、ICNS、JPEG XL、JPEG 2000、PSD/PSB、TGA、PPM、HEIC、QOI、DDS、PCX、MNG、CUR、GIMP XCF、相机 RAW、DICOM、OpenEXR、HDR、FITS、JPEG XR、iPhone 实况照片（仅读取） | PNG、JPG、WEBP、TIFF、BMP、GIF、JPEG XL、JPEG 2000、TGA、PPM、PAM、SGI、Sun Raster、PCX、XBM、XPM、WBMP、MIFF、DPX、FITS、MNG、DDS…、PDF、PS、EPS；缩放、灰度 |
| **矢量图** SVG、SVGZ、AI、EPS、PS | PDF（矢量）、PNG 等图片、SVG ↔ SVGZ、SVG → DXF |
| **PDF** | DOCX、HWPX、TXT、MD、HTML、PNG、JPG、WEBP、BMP、TIFF、GIF、JPEG XL…、CBZ、PPTX、XLSX、ODS、CSV、EPUB、KEPUB、FB2 |
| **文档** DOCX、DOCM、DOTX、DOTM、TXT、Markdown、HTML、MHTML、EML、Outlook MSG、OFD、EPUB、MOBI、FB2… | DOCX/DOCM/DOTX/DOTM、HWPX、EPUB、KEPUB、FB2、HTMLZ、TXTZ、TXT、MD、HTML、XLSX、ODS、CSV、CBZ |
| **表格** XLSX、XLSM、XLTX、XLS、XLT、ODS、CSV、TSV、OMV、FODS | XLSX、XLSM、XLTX、ODS、CSV、TSV、JSON、YAML、TOML、XML、vCard/iCalendar、HWPX、HTML |
| **演示文稿** PPTX、PPTM、POTX、POTM、PPSX、PPSM | PPTX/PPTM/POTX/POTM/PPSX/PPSM、DOCX、HWPX、TXT、MD、HTML |
| **HWP** HWPX | HWPX、DOCX/DOCM/DOTX/DOTM、TXT、MD、HTML |
| **文本** TXT、Markdown、HTML、MHTML、reStructuredText、LaTeX、Org、AsciiDoc、MediaWiki、DocBook、Jupyter、Textile、man、OPML | TXT、DOCX/DOCM/DOTX/DOTM、HWPX、EPUB、KEPUB、FB2、HTMLZ、TXTZ、HTML |
| **电子书** EPUB、KEPUB、MOBI、AZW3、AZW、AZW4、FB2、CBZ、CBR、CB7、CBT、CBC、HTMLZ、TXTZ | EPUB、KEPUB、FB2、HTMLZ、TXTZ、DOCX/DOCM/DOTX/DOTM、TXT、MD、HTML、HWPX |
| **字幕** SRT、ASS/SSA、WebVTT、SAMI、LRC、TTML、MicroDVD、SCC | 互相转换（UTF-8） |
| **数据** JSON、JSON Lines、YAML、TOML、XML、vCard、iCalendar | 互相转换、CSV、XLSX |
| **字体** TTF、OTF、WOFF、WOFF2、EOT | 互相转换、FON → 每个尺寸一个文件 |
| **地理信息** Shapefile、GeoJSON、KML、KMZ、GPX、RTZ、Garmin FIT、OSM | 互相转换、CSV、XLSX、JSON |

Android 版暂不支持：视频/音频（FFmpeg）、压缩包（7-Zip）、HWP（rhwp/Unhwp）、Office → PDF（LibreOffice）、PDF 合并/拆分/压缩、CAD、3D 模型、图片 → SVG 描摹、HEIC/AVIF 写入。

## 安装

在 [Releases](https://github.com/ENDDREAM-ZM/FileConverter/releases/latest) 页面下载 APK（arm64，Android 10 及以上）。本仓库不发布源代码。

## 致谢

基于 [Filee](https://github.com/KnifeLemon/Filee) 2.8.0（MIT）移植。Android 版内置 GraphicsMagick（MIT）、SkiaSharp（MIT）、HarfBuzzSharp（MIT）、Svg.Skia（MIT）、PDFtoImage（MIT）、PDFium（BSD-3-Clause / Apache-2.0）、PDFsharp（MIT）、PdfPig（Apache-2.0）、Markdig（BSD-2-Clause）、SharpCompress（MIT）等开源组件，完整列表见应用内 **设置 → 开源许可**。

## 许可

MIT 许可证。详见原项目 [Filee](https://github.com/KnifeLemon/Filee)。
