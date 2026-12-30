// Android file plumbing: Storage Access Framework picking, copy to app cache, saving results to Downloads
// through MediaStore (API 29+), and opening/sharing the result.

using Android.Content;
using Android.Provider;
using Filee.Core.Formats;
using Uri = Android.Net.Uri;

namespace Filee.Android;

public sealed record PickedFile(string Path, string Name, long Size, string? FormatId, string? FormatName, FormatCategory? Category);

public sealed record SavedFile(string Name, string LocalPath, string MimeType, Uri? ContentUri);

public static class AndroidStorage
{
    public const int PickRequestCode = 4201;

    public static event Action<IReadOnlyList<PickedFile>>? Picked;

    public static void RaisePicked(IReadOnlyList<PickedFile> files) => Picked?.Invoke(files);

    private static Context Ctx => global::Android.App.Application.Context;

    public static void PickFiles()
    {
        var activity = MainActivity.Current ?? throw new InvalidOperationException("No activity");
        var intent = new Intent(Intent.ActionOpenDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("*/*");
        intent.PutExtra(Intent.ExtraAllowMultiple, true);
        intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantPersistableUriPermission);
        activity.StartActivityForResult(intent, PickRequestCode);
    }

    public static void HandleActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode != PickRequestCode || resultCode != Result.Ok || data is null)
            return;
        var uris = CollectUris(data);
        if (uris.Count == 0)
            return;
        Task.Run(() =>
        {
            var picked = CopyToInbox(uris);
            if (picked.Count > 0)
                Picked?.Invoke(picked);
        });
    }

    public static IReadOnlyList<Uri> CollectUris(Intent data)
    {
        var list = new List<Uri>();
        var clip = data.ClipData;
        if (clip is not null)
        {
            for (var i = 0; i < clip.ItemCount; i++)
                if (clip.GetItemAt(i)?.Uri is { } u)
                    list.Add(u);
        }
        if (list.Count == 0 && data.Data is { } single)
            list.Add(single);
        return list;
    }

    public static IReadOnlyList<PickedFile> CopyToInbox(IEnumerable<Uri> uris)
    {
        var result = new List<PickedFile>();
        var resolver = Ctx.ContentResolver;
        if (resolver is null)
            return result;
        foreach (var uri in uris)
        {
            try
            {
                var name = QueryName(resolver, uri) ?? $"file_{result.Count + 1}";
                name = Sanitize(name);
                var dir = Path.Combine(Ctx.FilesDir!.AbsolutePath, "inbox", Guid.NewGuid().ToString("N")[..10]);
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, name);
                using (var input = resolver.OpenInputStream(uri))
                using (var output = File.Create(path))
                {
                    if (input is null)
                        continue;
                    input.CopyTo(output);
                }
                var size = new FileInfo(path).Length;
                var format = FormatRegistry.Detect(path);
                result.Add(new PickedFile(path, name, size, format?.Id, format?.DisplayName, format?.Category));
            }
            catch
            {
                // Skip a file we cannot read; the rest of the selection still arrives.
            }
        }
        return result;
    }

    private static string? QueryName(ContentResolver resolver, Uri uri)
    {
        try
        {
            using var cursor = resolver.Query(uri, [OpenableColumns.DisplayName], null, null, null);
            if (cursor is not null && cursor.MoveToFirst())
                return cursor.GetString(0);
        }
        catch
        {
        }
        return uri.LastPathSegment;
    }

    private static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Select(c => invalid.Contains(c) || c == '/' || c == '\\' ? '_' : c).ToArray();
        var cleaned = new string(chars).Trim().Trim('.');
        return string.IsNullOrEmpty(cleaned) ? "file" : cleaned;
    }

    public static string MimeType(string path)
    {
        var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        return ext switch
        {
            "png" => "image/png",
            "jpg" or "jpeg" => "image/jpeg",
            "webp" => "image/webp",
            "gif" => "image/gif",
            "bmp" => "image/bmp",
            "tif" or "tiff" => "image/tiff",
            "svg" => "image/svg+xml",
            "pdf" => "application/pdf",
            "txt" or "md" => "text/plain",
            "html" or "htm" => "text/html",
            "csv" => "text/csv",
            "json" => "application/json",
            "xml" => "application/xml",
            "docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            "odt" => "application/vnd.oasis.opendocument.text",
            "ods" => "application/vnd.oasis.opendocument.spreadsheet",
            "odp" => "application/vnd.oasis.opendocument.presentation",
            "epub" => "application/epub+zip",
            "zip" => "application/zip",
            "7z" => "application/x-7z-compressed",
            "rar" => "application/vnd.rar",
            "tar" => "application/x-tar",
            "gz" => "application/gzip",
            "mp3" => "audio/mpeg",
            "wav" => "audio/wav",
            "flac" => "audio/flac",
            "ogg" => "audio/ogg",
            "mp4" => "video/mp4",
            "webm" => "video/webm",
            "mkv" => "video/x-matroska",
            "srt" => "application/x-subrip",
            "ttf" => "font/ttf",
            "otf" => "font/otf",
            "woff" => "font/woff",
            "woff2" => "font/woff2",
            _ => "application/octet-stream",
        };
    }

    /// <summary>Copies a converted file to the shared Downloads/Filee folder (MediaStore, Android 10+).</summary>
    public static SavedFile SaveToDownloads(string path)
    {
        var name = Path.GetFileName(path);
        var mime = MimeType(path);
        try
        {
            var values = new ContentValues();
            values.Put(MediaStore.IMediaColumns.DisplayName, name);
            values.Put(MediaStore.IMediaColumns.MimeType, mime);
            values.Put(MediaStore.IMediaColumns.RelativePath, global::Android.OS.Environment.DirectoryDownloads + "/File Converter");
            var uri = Ctx.ContentResolver!.Insert(MediaStore.Downloads.ExternalContentUri!, values);
            if (uri is not null)
            {
                using (var output = Ctx.ContentResolver.OpenOutputStream(uri))
                using (var input = File.OpenRead(path))
                {
                    if (output is not null)
                        input.CopyTo(output);
                }
                return new SavedFile(name, path, mime, uri);
            }
        }
        catch
        {
        }
        // Fallback: keep the file in the app's external files folder (no permission needed).
        try
        {
            var folder = Ctx.GetExternalFilesDir(global::Android.OS.Environment.DirectoryDownloads)?.AbsolutePath
                         ?? Path.Combine(Ctx.FilesDir!.AbsolutePath, "downloads");
            Directory.CreateDirectory(folder);
            var dest = Path.Combine(folder, name);
            File.Copy(path, dest, overwrite: true);
            return new SavedFile(name, dest, mime, null);
        }
        catch
        {
            return new SavedFile(name, path, mime, null);
        }
    }

    public static void OpenUrl(string url)
    {
        var activity = MainActivity.Current;
        if (activity is null)
            return;
        try
        {
            var intent = new Intent(Intent.ActionView, Uri.Parse(url));
            intent.AddFlags(ActivityFlags.NewTask);
            activity.StartActivity(intent);
        }
        catch
        {
        }
    }

    public static void Open(SavedFile file)
    {
        var activity = MainActivity.Current;
        if (activity is null)
            return;
        try
        {
            var intent = new Intent(Intent.ActionView);
            if (file.ContentUri is not null)
            {
                intent.SetDataAndType(file.ContentUri, file.MimeType);
                intent.AddFlags(ActivityFlags.GrantReadUriPermission);
            }
            else
            {
                var uri = Uri.FromFile(new Java.IO.File(file.LocalPath));
                intent.SetDataAndType(uri, file.MimeType);
                intent.AddFlags(ActivityFlags.GrantReadUriPermission);
            }
            activity.StartActivity(intent);
        }
        catch
        {
            // No viewer for this type; the file is still saved.
        }
    }

    public static void Share(SavedFile file)
    {
        var activity = MainActivity.Current;
        if (activity is null)
            return;
        try
        {
            var intent = new Intent(Intent.ActionSend);
            intent.SetType(file.MimeType);
            if (file.ContentUri is not null)
            {
                intent.PutExtra(Intent.ExtraStream, file.ContentUri);
                intent.AddFlags(ActivityFlags.GrantReadUriPermission);
            }
            else
            {
                intent.PutExtra(Intent.ExtraStream, Uri.FromFile(new Java.IO.File(file.LocalPath)));
                intent.AddFlags(ActivityFlags.GrantReadUriPermission);
            }
            activity.StartActivity(Intent.CreateChooser(intent, "分享"));
        }
        catch
        {
        }
    }
}
