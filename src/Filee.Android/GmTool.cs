// Runs the bundled GraphicsMagick (Termux arm64 build, packaged as native libs) as a child process.
// Android's ProcessBuilder is used there; on the host (headless tests) System.Diagnostics.Process is used.

using System.Text;

namespace Filee.Android;

internal static class GmTool
{
    /// <summary>Test hook: folder holding libgm.so and its libraries (null on Android = nativeLibraryDir).</summary>
    public static string? RootOverride { get; set; }
    public static string? CacheOverride { get; set; }
    public static string? FilesOverride { get; set; }

    public static string NativeDir
    {
        get
        {
            if (RootOverride is not null)
                return RootOverride;
#if ANDROID
            var context = global::Android.App.Application.Context;
            return context.ApplicationInfo?.NativeLibraryDir ?? AppContext.BaseDirectory;
#else
            return Path.Combine(AppContext.BaseDirectory, "native");
#endif
        }
    }

    public static string GmPath => Path.Combine(NativeDir, "libgm.so");

    public static bool Available => File.Exists(GmPath);

    private static string CacheDir =>
        CacheOverride ??
#if ANDROID
        global::Android.App.Application.Context.CacheDir?.AbsolutePath ??
#endif
        Path.GetTempPath();

    private static string FilesDir =>
        FilesOverride ??
#if ANDROID
        global::Android.App.Application.Context.FilesDir?.AbsolutePath ??
#endif
        Path.GetTempPath();

    public static async Task<(int Exit, string Output)> RunAsync(string workingDirectory, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(workingDirectory);
#if ANDROID
        var command = new List<string>(arguments.Count + 1) { GmPath };
        command.AddRange(arguments);
        var builder = new Java.Lang.ProcessBuilder(command);
        builder.RedirectErrorStream(true);
        var environment = builder.Environment();
        environment["LD_LIBRARY_PATH"] = NativeDir;
        environment["TMPDIR"] = CacheDir;
        environment["MAGICK_TMPDIR"] = CacheDir;
        environment["HOME"] = FilesDir;
        builder.Directory(new Java.IO.File(workingDirectory));
        var process = builder.Start() ?? throw new InvalidOperationException("GraphicsMagick did not start");
        using var registration = cancellationToken.Register(() =>
        {
            try { process.Destroy(); } catch { }
        });
        var output = new StringBuilder();
        using (var reader = new Java.IO.BufferedReader(new Java.IO.InputStreamReader(process.InputStream)))
        {
            while (reader.ReadLine() is { } line)
                output.AppendLine(line);
        }
        await Task.Run(() => process.WaitFor(), cancellationToken);
        return (process.ExitValue(), output.ToString());
#else
        var info = new System.Diagnostics.ProcessStartInfo
        {
            FileName = GmPath,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
            info.ArgumentList.Add(argument);
        info.Environment["LD_LIBRARY_PATH"] = NativeDir;
        info.Environment["TMPDIR"] = CacheDir;
        info.Environment["MAGICK_TMPDIR"] = CacheDir;
        info.Environment["HOME"] = FilesDir;
        using var child = System.Diagnostics.Process.Start(info) ?? throw new InvalidOperationException("GraphicsMagick did not start");
        var stdout = child.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderr = child.StandardError.ReadToEndAsync(cancellationToken);
        await child.WaitForExitAsync(cancellationToken);
        return (child.ExitCode, await stdout + await stderr);
#endif
    }
}
