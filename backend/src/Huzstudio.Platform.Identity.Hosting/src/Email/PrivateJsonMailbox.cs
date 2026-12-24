using System.Text.Json;

namespace Huzstudio.Platform.Identity.Hosting;

public sealed class PrivateJsonMailbox(string directory, TimeProvider clock)
{
    public void RemoveExpired()
    {
        foreach (string file in Directory.EnumerateFiles(directory, "*.json"))
        { if (File.GetLastWriteTimeUtc(file) < clock.GetUtcNow().UtcDateTime.AddHours(-1)) { File.Delete(file); } }
    }
    public async Task WriteAsync<T>(Guid id, T message, DateTimeOffset expires, CancellationToken token)
    {
        RemoveExpired(); string target = Path.Combine(directory, id.ToString("N") + ".json"); if (File.Exists(target)) { return; }
        if (Directory.EnumerateFiles(directory, "*.json").Take(100).Count() >= 100) { throw new InvalidOperationException("Local identity mailbox is full."); }
        string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            if (OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            await using (var stream = new FileStream(temporary, new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Options = FileOptions.Asynchronous, UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite }))
            { await JsonSerializer.SerializeAsync(stream, message, cancellationToken: token); await stream.FlushAsync(token); }
            try { File.Move(temporary, target, false); File.SetLastWriteTimeUtc(target, expires.UtcDateTime.AddHours(-1)); }
            catch (IOException) when (File.Exists(target)) { }
        }
        finally { if (File.Exists(temporary)) { File.Delete(temporary); } }
    }
}
