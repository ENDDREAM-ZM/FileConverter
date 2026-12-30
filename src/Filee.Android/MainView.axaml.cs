using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Button = Avalonia.Controls.Button;
using TextBlock = Avalonia.Controls.TextBlock;
using Orientation = Avalonia.Layout.Orientation;
using Path = System.IO.Path;
using Avalonia.Threading;
using Filee.Core.Conversion;
using Filee.Core.Formats;
using Filee.Core.Presets;

namespace Filee.Android;

public partial class MainView : UserControl
{
    private readonly List<PickedFile> _files = [];
    private readonly List<ResultItem> _results = [];
    private FileeHost? _host;
    private RoutePlanner? _planner;
    private string? _target;
    private bool _busy;
    private bool _hostReady;
    private bool _started;
    private string _theme = "md3";
    private string _page = "convert";

    private sealed record ResultItem(bool Ok, string SourceName, string Message, SavedFile? Saved);

    public MainView()
    {
        InitializeComponent();
        PickButton.Click += (_, _) => AndroidStorage.PickFiles();
        ClearButton.Click += (_, _) => ClearFiles();
        ConvertButton.Click += async (_, _) => await ConvertAsync();
        Md3Button.Click += (_, _) => ApplyTheme("md3");
        GlassButton.Click += (_, _) => ApplyTheme("liquidglass");
        ConvertTab.Click += (_, _) => ShowPage("convert");
        SettingsTab.Click += (_, _) => ShowPage("settings");
        QualitySlider.ValueChanged += (_, e) => QualityValue.Text = ((int)e.NewValue).ToString();
        AndroidStorage.Picked += OnPicked;
        AttachedToVisualTree += (_, _) => EnsureStarted();
        BuildLicenseList();
        ApplyTheme("md3");
        ShowPage("convert");
        UpdateUi();
    }

    private void EnsureStarted()
    {
        if (_started)
            return;
        _started = true;
        ApplyChrome();
        StatusText.Text = "正在加载转换引擎…";
        Task.Run(() =>
        {
            try
            {
                var filesDir = global::Android.App.Application.Context.FilesDir!.AbsolutePath;
                var host = new FileeHost(Path.Combine(filesDir, "filee"));
                // Warm up engine statuses on the background thread.
                var planner = host.Catalog.CreatePlanner();
                Dispatcher.UIThread.Post(() =>
                {
                    _host = host;
                    _planner = planner;
                    _hostReady = true;
                    StatusText.Text = "准备就绪";
                    UpdateUi();
                });
            }
            catch (Exception ex)
            {
                var root = ex.GetBaseException();
                var message = ex is TypeInitializationException && root != ex
                    ? $"{root.GetType().Name}: {root.Message}"
                    : $"{ex.GetType().Name}: {ex.Message}";
                Dispatcher.UIThread.Post(() => StatusText.Text = "引擎加载失败：" + message);
            }
        });
    }

    private void ShowPage(string page)
    {
        _page = page;
        ConvertPage.IsVisible = page == "convert";
        SettingsPage.IsVisible = page == "settings";
        PageTitle.Text = page == "convert" ? "转换" : "设置";
        ConvertTab.Classes.Set("selected", page == "convert");
        SettingsTab.Classes.Set("selected", page == "settings");
        try { ContentScroll.ScrollToHome(); } catch { }
    }

    private void BuildLicenseList()
    {
        LicenseList.Children.Clear();
        foreach (var (name, url) in LicenseComponents)
        {
            var button = new Button { Content = name, Classes = { "licenseLink" }, HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left };
            var target = url;
            button.Click += (_, _) => AndroidStorage.OpenUrl(target);
            LicenseList.Children.Add(button);
        }
    }

    /// <summary>Open-source components used by this Android build. Each entry links to its project page.</summary>
    private static readonly (string Name, string Url)[] LicenseComponents =
    [
        ("Avalonia UI", "https://github.com/AvaloniaUI/Avalonia"),
        (".NET Runtime / .NET for Android", "https://github.com/dotnet/android"),
        ("SkiaSharp", "https://github.com/mono/SkiaSharp"),
        ("HarfBuzzSharp", "https://github.com/mono/SkiaSharp"),
        ("Svg.Skia (Svg, ShimSkiaSharp, ExCSS)", "https://github.com/wieslawsoltes/Svg.Skia"),
        ("PDFtoImage", "https://github.com/sungaila/PDFtoImage"),
        ("PDFium (bblanchon.PDFium)", "https://github.com/bblanchon/pdfium-binaries"),
        ("PDFsharp", "https://github.com/empira/PDFsharp"),
        ("PdfPig", "https://github.com/UglyToad/PdfPig"),
        ("Markdig", "https://github.com/xoofx/markdig"),
        ("SharpCompress", "https://github.com/adamhathcock/sharpcompress"),
        ("LTRData.DiscUtils (Iso9660, Udf, Streams, Core)", "https://github.com/LTRData/DiscUtils"),
        ("LTRData.Extensions", "https://github.com/LTRData/Library"),
        ("ExcelNumberFormat", "https://github.com/andersnm/ExcelNumberFormat"),
        ("ExcelDataReader", "https://github.com/ExcelDataReader/ExcelDataReader"),
        ("MimeKitLite", "https://github.com/jstedfast/MimeKit"),
        ("MsgReader", "https://github.com/Sicos1977/MSGReader"),
        ("OpenMcdf", "https://github.com/openmcdf/openmcdf"),
        ("RtfPipe", "https://github.com/erdomke/RtfPipe"),
        ("UTF.Unknown", "https://github.com/CharsetDetector/UTF-unknown"),
        ("Microsoft.Maui.Graphics", "https://github.com/dotnet/maui"),
        ("Microsoft.IO.RecyclableMemoryStream", "https://github.com/microsoft/Microsoft.IO.RecyclableMemoryStream"),
        ("YamlDotNet", "https://github.com/aaubry/YamlDotNet"),
        ("Tomlyn", "https://github.com/xoofx/Tomlyn"),
        ("ACadSharp (CSMath, CSUtilities)", "https://github.com/DomCR/ACadSharp"),
        ("SharpGLTF.Core", "https://github.com/vpenades/SharpGLTF"),
        ("AngleSharp", "https://github.com/AngleSharp/AngleSharp"),
        ("pypandoc-hwpx", "https://github.com/msjang/pypandoc-hwpx"),
        ("Microsoft.Extensions.*", "https://github.com/dotnet/runtime"),
        ("System.Formats.Nrbf", "https://github.com/dotnet/runtime"),
        ("System.Security.Cryptography.Pkcs", "https://github.com/dotnet/runtime"),
        ("Unhwp", "https://github.com/iyulab/unhwp"),
        ("cu2qu (fontTools)", "https://github.com/fonttools/fonttools"),
        ("GraphicsMagick", "http://www.GraphicsMagick.org/"),
        ("libheif", "https://github.com/strukturag/libheif"),
        ("libde265", "https://github.com/strukturag/libde265"),
        ("libx264", "https://code.videolan.org/videolan/x264"),
        ("libjxl (libjxl, libjxl_cms, libjxl_threads)", "https://github.com/libjxl/libjxl"),
        ("libaom", "https://aomedia.googlesource.com/aom"),
        ("libwebp (libwebp, libwebpmux, libsharpyuv)", "https://chromium.googlesource.com/webm/libwebp"),
        ("libtiff", "https://gitlab.com/libtiff/libtiff"),
        ("libpng", "http://www.libpng.org/pub/png/libpng.html"),
        ("libjpeg-turbo", "https://github.com/libjpeg-turbo/libjpeg-turbo"),
        ("libfreetype", "https://freetype.org/"),
        ("littlecms (lcms2)", "https://github.com/mm2/Little-CMS"),
        ("libxml2", "https://gitlab.gnome.org/GNOME/libxml2"),
        ("libjasper", "https://github.com/jasper-software/jasper"),
        ("libiconv", "https://www.gnu.org/software/libiconv/"),
        ("libbrotli (common, dec, enc)", "https://github.com/google/brotli"),
        ("libhwy (Highway)", "https://github.com/google/highway"),
        ("zlib", "https://zlib.net/"),
        ("liblzma (XZ Utils)", "https://tukaani.org/xz/"),
        ("zstd", "https://github.com/facebook/zstd"),
        ("libbz2", "https://sourceware.org/bzip2/"),
        ("libc++ (libc++_shared)", "https://libcxx.llvm.org/"),
        ("libandroid-posix-semaphore", "https://github.com/termux/termux-packages"),
        ("Termux packages (arm64 builds)", "https://github.com/termux/termux-packages"),
    ];

    private void OnPicked(IReadOnlyList<PickedFile> files) => Dispatcher.UIThread.Post(() => AddFiles(files));

    private void AddFiles(IReadOnlyList<PickedFile> files)
    {
        foreach (var f in files)
        {
            if (_files.All(x => x.Path != f.Path))
                _files.Add(f);
        }
        UpdateUi();
    }

    private void ClearFiles()
    {
        if (_busy)
            return;
        _files.Clear();
        _results.Clear();
        _target = null;
        UpdateUi();
    }

    private void ApplyTheme(string theme)
    {
        _theme = theme;
        Root.Classes.Set("md3", theme == "md3");
        Root.Classes.Set("glass", theme == "liquidglass");
        var uri = new Uri(theme == "md3"
            ? "avares://Filee.Android/Themes/MD3.axaml"
            : "avares://Filee.Android/Themes/LiquidGlass.axaml");
        if (AvaloniaXamlLoader.Load(uri) is ResourceDictionary dictionary)
            Root.Resources = dictionary;
        Md3Button.Classes.Set("selected", theme == "md3");
        GlassButton.Classes.Set("selected", theme == "liquidglass");
        ApplyChrome();
    }

    private void ApplyChrome()
    {
        if (TopLevel.GetTopLevel(this)?.InsetsManager is { } insets)
        {
            try
            {
                insets.DisplayEdgeToEdgePreference = false;
                insets.SystemBarColor = Color.Parse(_theme == "md3" ? "#FEF7FF" : "#283D75");
            }
            catch
            {
            }
        }
#if ANDROID
        MainActivity.ApplySystemBarIcons(_theme == "md3");
#endif
    }

    private void UpdateUi()
    {
        RefreshFileList();
        RefreshTargets();
        RefreshResults();
        UpdateConvertState();
    }

    private void UpdateConvertState()
    {
        ConvertButton.IsEnabled = !_busy && _hostReady && _target is not null && _files.Any(f => f.FormatId is not null);
        PickButton.IsEnabled = !_busy;
        ClearButton.IsEnabled = !_busy && _files.Count > 0;
        ConvertButton.Content = _busy ? "转换中…" : "开始转换";
    }

    private void RefreshFileList()
    {
        FileListPanel.Children.Clear();
        EmptyHint.IsVisible = _files.Count == 0;
        foreach (var file in _files)
        {
            var name = new TextBlock
            {
                Text = file.Name,
                FontSize = 14,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 600,
                Classes = { "fileName" },
            };
            var formatText = file.FormatId is null ? "未知格式" : $"{file.FormatName} · {file.FormatId}";
            var cap = new TextBlock
            {
                Text = $"{formatText} · {FormatSize(file.Size)}",
                Classes = { "caption" },
                TextTrimming = TextTrimming.CharacterEllipsis,
            };
            var info = new StackPanel { Spacing = 2 };
            info.Children.Add(name);
            info.Children.Add(cap);

            var remove = new Button { Content = "✕", Classes = { "icon" }, VerticalAlignment = VerticalAlignment.Center };
            remove.Click += (_, _) =>
            {
                if (_busy)
                    return;
                _files.Remove(file);
                UpdateUi();
            };

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            Grid.SetColumn(remove, 1);
            row.Children.Add(info);
            row.Children.Add(remove);
            FileListPanel.Children.Add(new Border { Classes = { "fileRow" }, Child = row });
        }
    }

    private void RefreshTargets()
    {
        if (_planner is null || _files.Count == 0)
        {
            FormatWrap.Children.Clear();
            FormatHint.Text = _hostReady ? "先选择文件。" : "正在加载转换引擎…";
            return;
        }

        var sourceFormats = _files.Where(f => f.FormatId is not null).Select(f => f.FormatId!).Distinct().ToList();
        if (sourceFormats.Count == 0)
        {
            FormatWrap.Children.Clear();
            FormatHint.Text = "所选文件格式不受支持。";
            _target = null;
            return;
        }

        HashSet<string>? common = null;
        foreach (var source in sourceFormats)
        {
            var here = FormatRegistry.Known.Where(t => t.Writable && _planner.CanConvert(source, t.Id)).Select(t => t.Id).ToHashSet();
            common = common is null ? here : [.. common.Intersect(here)];
        }

        // The project's format table groups every source by its kind: an image offers image formats, PDF and SVG;
        // a PDF offers documents, images, text, e-books, slides and SVG; and so on. Only targets in the allowed
        // categories are shown, then the route planner decides which of those the Android engines can make.
        var sourceCategories = sourceFormats
            .Select(id => FormatRegistry.FindById(id)?.Category)
            .Where(c => c is not null)
            .Select(c => c!.Value)
            .Distinct()
            .ToList();
        HashSet<FormatCategory>? allowed = null;
        foreach (var category in sourceCategories)
        {
            var here = AllowedTargets(category);
            allowed = allowed is null ? here : [.. allowed.Intersect(here)];
        }
        string[] preferredOrder = ["png", "jpg", "webp", "pdf", "docx", "txt", "md", "html", "xlsx", "pptx", "csv", "svg", "epub"];
        var targets = FormatRegistry.Known
            .Where(t => common is not null && common.Contains(t.Id) && allowed is not null &&
                        sourceCategories.Any(c => AllowTarget(c, t)))
            .OrderBy(t => preferredOrder.Contains(t.Id) ? Array.IndexOf(preferredOrder, t.Id) : 1000 + (int)t.Category * 100 + (int)t.DisplayName[0])
            .ThenBy(t => t.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (_target is null || targets.All(t => t.Id != _target))
        {
            string[] preferred = ["png", "jpg", "webp", "pdf", "docx", "txt", "md", "html", "xlsx", "pptx", "csv", "svg", "epub"];
            // Prefer a real conversion over "same format as the source" when one exists.
            _target = preferred.FirstOrDefault(p => !sourceFormats.Contains(p) && targets.Any(t => t.Id == p))
                      ?? targets.FirstOrDefault(t => !sourceFormats.Contains(t.Id))?.Id
                      ?? targets.FirstOrDefault()?.Id;
        }

        FormatWrap.Children.Clear();
        var shown = targets.Take(80).ToList();
        foreach (var format in shown)
        {
            var button = new Button { Content = format.DisplayName, Classes = { "chip" } };
            if (format.Id == _target)
                button.Classes.Add("selected");
            var id = format.Id;
            button.Click += (_, _) =>
            {
                if (_busy)
                    return;
                _target = id;
                RefreshTargets();
                UpdateConvertState();
                UpdateFormatHint(targets);
            };
            FormatWrap.Children.Add(button);
        }
        UpdateFormatHint(targets);
    }

    private void UpdateFormatHint(List<FileFormat> targets)
    {
        if (_target is null)
        {
            FormatHint.Text = "没有可用的目标格式。";
            return;
        }
        var current = FormatRegistry.FindById(_target);
        var label = current is null ? _target : $"{current.DisplayName}（{CategoryName(current.Category)}）";
        var more = targets.Count > 80 ? $" · 共 {targets.Count} 个，显示前 80 个" : "";
        FormatHint.Text = $"{_files.Count} 个文件 → {label}{more}";
    }

    /// <summary>Whether the table lists <paramref name="target"/> for a source of <paramref name="source"/> kind.</summary>
    private static bool AllowTarget(FormatCategory source, FileFormat target)
    {
        if (!AllowedTargets(source).Contains(target.Category))
            return false;
        // Vector targets in other rows are SVG only ("PDF、SVG（描摹）", "PDF（矢量）"); EPS/PS/EMF/... are for vector sources.
        if (target.Category == FormatCategory.Vector && source != FormatCategory.Vector)
            return target.Id is "svg" or "svgz";
        return true;
    }

    /// <summary>Target categories the project's supported-formats table lists for each kind of source.</summary>
    private static HashSet<FormatCategory> AllowedTargets(FormatCategory source) => source switch
    {
        FormatCategory.Image => [FormatCategory.Image, FormatCategory.Pdf, FormatCategory.Vector, FormatCategory.Video],
        FormatCategory.Vector => [FormatCategory.Vector, FormatCategory.Pdf, FormatCategory.Image, FormatCategory.Cad],
        FormatCategory.Pdf => [FormatCategory.Pdf, FormatCategory.Document, FormatCategory.Hwp, FormatCategory.Text,
            FormatCategory.Image, FormatCategory.Ebook, FormatCategory.Presentation, FormatCategory.Vector],
        FormatCategory.Document => [FormatCategory.Document, FormatCategory.Pdf, FormatCategory.Hwp, FormatCategory.Ebook, FormatCategory.Text],
        FormatCategory.Spreadsheet => [FormatCategory.Spreadsheet, FormatCategory.Pdf, FormatCategory.Data, FormatCategory.Hwp, FormatCategory.Text],
        FormatCategory.Presentation => [FormatCategory.Presentation, FormatCategory.Pdf, FormatCategory.Image, FormatCategory.Document, FormatCategory.Hwp],
        FormatCategory.Hwp => [FormatCategory.Hwp, FormatCategory.Pdf, FormatCategory.Image, FormatCategory.Document, FormatCategory.Text],
        FormatCategory.Text => [FormatCategory.Text, FormatCategory.Pdf, FormatCategory.Document, FormatCategory.Hwp, FormatCategory.Ebook, FormatCategory.Presentation],
        FormatCategory.Ebook => [FormatCategory.Ebook, FormatCategory.Pdf, FormatCategory.Document, FormatCategory.Text, FormatCategory.Hwp],
        FormatCategory.Video => [FormatCategory.Video, FormatCategory.Audio, FormatCategory.Image, FormatCategory.Subtitle],
        FormatCategory.Audio => [FormatCategory.Audio],
        FormatCategory.Subtitle => [FormatCategory.Subtitle],
        FormatCategory.Archive => [FormatCategory.Archive],
        FormatCategory.Cad => [FormatCategory.Cad, FormatCategory.Pdf, FormatCategory.Vector, FormatCategory.Image],
        FormatCategory.Font => [FormatCategory.Font],
        FormatCategory.Data => [FormatCategory.Data, FormatCategory.Spreadsheet],
        FormatCategory.Model3D => [FormatCategory.Model3D, FormatCategory.Image],
        FormatCategory.Geo => [FormatCategory.Geo, FormatCategory.Data, FormatCategory.Spreadsheet],
        _ => [source],
    };

    private static string CategoryName(FormatCategory category) => category switch
    {
        FormatCategory.Image => "图片",
        FormatCategory.Pdf => "PDF 文档",
        FormatCategory.Document => "文档",
        FormatCategory.Spreadsheet => "表格",
        FormatCategory.Presentation => "演示文稿",
        FormatCategory.Hwp => "HWP",
        FormatCategory.Text => "文本",
        FormatCategory.Video => "视频",
        FormatCategory.Audio => "音频",
        FormatCategory.Ebook => "电子书",
        FormatCategory.Archive => "压缩包",
        FormatCategory.Vector => "矢量图",
        FormatCategory.Cad => "CAD",
        FormatCategory.Font => "字体",
        FormatCategory.Subtitle => "字幕",
        FormatCategory.Data => "数据",
        FormatCategory.Model3D => "3D 模型",
        FormatCategory.Geo => "地理数据",
        _ => "其它",
    };

    private async Task ConvertAsync()
    {
        if (_busy || _host is null || _planner is null || _target is null)
            return;
        var files = _files.Where(f => f.FormatId is not null).ToList();
        if (files.Count == 0)
            return;

        _busy = true;
        _results.Clear();
        ResultsPanel.Children.Clear();
        ResultsHint.IsVisible = true;
        ResultsHint.Text = "转换中…";
        Progress.Value = 0;
        StatusText.Text = "正在转换…";
        UpdateConvertState();

        var outputFolder = Path.Combine(global::Android.App.Application.Context.CacheDir!.AbsolutePath, "out", DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(outputFolder);
        var preset = FileeHost.MakePreset(_target, outputFolder);
        preset.Image.Quality = (int)QualitySlider.Value;
        var job = new ConversionJob(files.Select(f => f.Path).ToList(), preset, _target,
            folderSources: files.Where(f => f.FormatId is null).Select(f => f.Path).ToHashSet(StringComparer.Ordinal));

        void OnUpdated(object? sender, ConversionJob updated)
        {
            if (!ReferenceEquals(updated, job))
                return;
            var progress = updated.Files.Count == 0 ? 0 : updated.Files.Average(f => f.State is FileState.Done ? 1 : Math.Clamp(f.Progress, 0, 1));
            var done = updated.Files.Count(f => f.State is FileState.Done or FileState.Failed or FileState.Skipped or FileState.Cancelled);
            Dispatcher.UIThread.Post(() =>
            {
                if (!_busy)
                    return;
                Progress.Value = progress;
                StatusText.Text = $"正在转换 {done}/{updated.Files.Count}…";
            });
        }

        _host.Queue.JobUpdated += OnUpdated;
        try
        {
            await Task.Run(() => _host.Queue.RunAsync(job));
        }
        catch (Exception ex)
        {
            StatusText.Text = "转换出错：" + ex.Message;
        }
        finally
        {
            _host.Queue.JobUpdated -= OnUpdated;
        }

        // Save outputs to Downloads and build the result list on the UI thread.
        var results = new List<ResultItem>();
        foreach (var file in job.Files)
        {
            var sourceName = Path.GetFileName(file.SourcePath);
            if (file.State == FileState.Done && file.Outputs.Count > 0)
            {
                foreach (var output in file.Outputs)
                {
                    try
                    {
                        var saved = await Task.Run(() => AndroidStorage.SaveToDownloads(output));
                        results.Add(new ResultItem(true, sourceName, $"保存到 下载/Filee/{saved.Name}", saved));
                    }
                    catch (Exception ex)
                    {
                        results.Add(new ResultItem(true, sourceName, "已转换，保存失败：" + ex.Message, null));
                    }
                }
            }
            else if (file.State == FileState.Skipped)
            {
                results.Add(new ResultItem(false, sourceName, "已跳过（输出文件已存在）", null));
            }
            else
            {
                var reason = file.ErrorKey is not null ? ErrorText(file.ErrorKey, file.ErrorDetail) : file.ErrorDetail ?? "转换失败";
                results.Add(new ResultItem(false, sourceName, reason, null));
            }
        }

        _busy = false;
        _results.AddRange(results);
        Progress.Value = 1;
        var ok = results.Count(r => r.Ok);
        var fail = results.Count - ok;
        StatusText.Text = fail == 0 ? $"完成：{ok} 个输出" : $"完成 {ok} 个，失败 {fail} 个";
        ResultsHint.IsVisible = results.Count == 0;
        if (results.Count == 0)
            ResultsHint.Text = "没有生成文件。";
        RefreshResults();
        UpdateConvertState();
        ContentScroll.ScrollToEnd();
    }

    private static string ErrorText(string key, string? detail)
    {
        if (detail is not null && detail.Contains("Magick", StringComparison.OrdinalIgnoreCase))
            return "该转换需要 ImageMagick，Android 版暂不支持";
        var message = key switch
        {
            "error.no_route" => "没有可用的转换路径",
            "error.unsupported_file" => "不支持的文件",
            "error.cancelled" => "已取消",
            _ => key,
        };
        return string.IsNullOrWhiteSpace(detail) ? message : $"{message}（{detail}）";
    }

    private void RefreshResults()
    {
        ResultsPanel.Children.Clear();
        if (_results.Count == 0)
        {
            ResultsHint.IsVisible = true;
            if (ResultsHint.Text == "还没有转换结果。")
                ResultsHint.IsVisible = true;
            return;
        }
        ResultsHint.IsVisible = false;
        foreach (var result in _results)
        {
            var title = new TextBlock
            {
                Text = result.SourceName,
                FontSize = 14,
                FontWeight = FontWeight.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Classes = { "resultTitle" },
            };
            var message = new TextBlock { Text = result.Message, Classes = { "caption" }, TextWrapping = TextWrapping.Wrap };
            if (!result.Ok)
                message.Classes.Add("error");

            var info = new StackPanel { Spacing = 2 };
            info.Children.Add(title);
            info.Children.Add(message);

            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            row.Children.Add(info);

            if (result.Saved is not null)
            {
                var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, VerticalAlignment = VerticalAlignment.Center };
                var open = new Button { Content = "打开", Classes = { "text" } };
                open.Click += (_, _) => AndroidStorage.Open(result.Saved);
                var share = new Button { Content = "分享", Classes = { "text" } };
                share.Click += (_, _) => AndroidStorage.Share(result.Saved);
                actions.Children.Add(open);
                actions.Children.Add(share);
                Grid.SetColumn(actions, 1);
                row.Children.Add(actions);
            }

            ResultsPanel.Children.Add(new Border { Classes = { "resultRow" }, Child = row });
        }
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.##} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):0.##} GB",
    };
}
