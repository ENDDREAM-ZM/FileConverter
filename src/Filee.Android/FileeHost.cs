// Wires Filee's conversion core to the Android app: settings, built-in converters and the job queue.

using Filee.Core.Conversion;
using Filee.Core.Formats;
using Filee.Core.Presets;
using Filee.Core.Settings;
using Filee.Engines;
using Filee.Engines.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Filee.Android;

public sealed class FileeHost : IAsyncDisposable
{
    public UserDataStore Store { get; }
    public ConverterCatalog Catalog { get; }
    public JobQueue Queue { get; }
    public EngineEnvironment Environment { get; }
    public IReadOnlyList<IConverter> Converters { get; }

    public FileeHost(string dataDirectory)
    {
        System.IO.Directory.CreateDirectory(dataDirectory);
        Environment = new EngineEnvironment(dataDirectory);
        EngineEnvironment.DownloadRoot = Path.Combine(dataDirectory, "engines");
        Store = new UserDataStore(dataDirectory);
        Store.Load();

        // On Android ImageMagick's native library does not exist. Engines that use it (directly or for
        // pictures inside documents) would fail at conversion time, so only the engines that were verified
        // to work without it are kept. SkiaImageConverter covers common raster conversions instead.
        var converters = new List<IConverter>();
        foreach (var converter in EngineRegistry.CreateAll(Environment))
        {
            if (!AndroidConverters.Contains(converter.Id))
                continue;
            if (converter.Id is "docx-writer" or "hwpx-writer")
                converters.Add(new EdgeFilteredConverter(converter, e => FormatRegistry.FindById(e.From)?.Category != FormatCategory.Image));
            else if (converter.Id == "vector")
                converters.Add(new EdgeFilteredConverter(converter, KeepVectorEdge));
            else
                converters.Add(converter);
        }
        converters.Add(new SkiaImageConverter());
        converters.Add(new SkiaPdfConverter());
        converters.Add(new SkiaSvgConverter());
        converters.Add(new GmImageConverter());
        Converters = converters;
        Catalog = new ConverterCatalog(converters) { Priority = Store.Settings.EnginePriority };
        Queue = new JobQueue(Catalog,
            EngineRegistry.FindPdfMerger(converters),
            log: System.Environment.GetEnvironmentVariable("FILEE_TRACE") == "1" ? new ConsoleLog<JobQueue>() : null,
            combiner: EngineRegistry.FindFileCombiner(converters),
            tiffMerger: EngineRegistry.FindTiffMerger(converters),
            mediaJoiner: EngineRegistry.FindMediaJoiner(converters),
            imageMemoryGate: new ImageMemoryGate(null));
    }

    public ValueTask DisposeAsync() => Queue.DisposeAsync();

    /// <summary>
    /// Engines that work on Android without ImageMagick's native library (verified on a build with the
    /// native library removed). Everything else is left out so the target list only offers conversions
    /// that can actually finish.
    /// </summary>
    private static readonly HashSet<string> AndroidConverters = new(StringComparer.OrdinalIgnoreCase)
    {
        "markdown", "spreadsheet", "ooxml", "pdf-text", "pdf-tables", "pdf-slides",
        "document-tables", "docx-writer", "hwpx-writer", "vector", "email", "p7m",
        "word-backup", "backup", "hls", "data", "fcpxml", "subtitle", "midi", "audacity",
        "font", "palette", "embroidery", "iso", "geo", "slides-md", "ebook",
    };

    /// <summary>Vector edges that draw with Svg.Skia (safe); raster tracing and SVG→raster need ImageMagick.</summary>
    private static bool KeepVectorEdge(ConversionEdge edge)
    {
        if (FormatRegistry.FindById(edge.From)?.Category == FormatCategory.Image)
            return false;
        return edge.To is "pdf" or "svg" or "svgz" or "dxf" or "md" || (edge.From == "mol" && edge.To == "png");
    }

    /// <summary>Presents a converter with only the edges that work on Android.</summary>
    private sealed class EdgeFilteredConverter(IConverter inner, Func<ConversionEdge, bool> keep) : IConverter
    {
        public string Id => inner.Id;
        public string DisplayName => inner.DisplayName;
        public IReadOnlyList<ConversionEdge> Edges { get; } = inner.Edges.Where(keep).ToList();
        public int MaxParallelism => inner.MaxParallelism;
        public EngineStatus GetStatus() => inner.GetStatus();
        public Task<IReadOnlyList<string>> ConvertAsync(ConversionStep step, IProgress<double>? progress, CancellationToken cancellationToken) =>
            inner.ConvertAsync(step, progress, cancellationToken);
    }

    private sealed class ConsoleLog<T> : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
                Console.Error.WriteLine($"[{logLevel}] {formatter(state, exception)} {exception}");
        }
    }

    public static Preset MakePreset(string targetFormat, string outputFolder)
    {
        var preset = new Preset { TargetFormat = targetFormat };
        preset.Output.Location = OutputLocation.CustomFolder;
        preset.Output.CustomFolder = outputFolder;
        preset.Output.Conflict = ConflictPolicy.Rename;
        return preset;
    }
}
