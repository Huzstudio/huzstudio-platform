using System.Collections.Concurrent;

namespace Huzstudio.Platform.Media;

internal sealed class TestImageStore : IImageStore
{
    private readonly ConcurrentDictionary<string, byte[]> objects = new();
    public bool Available => true;
    public Task PutAsync(string key, byte[] webp, CancellationToken cancellationToken)
    {
        WebpStoragePayload.Validate(webp);
        if (objects.Count >= 100) { throw new InvalidOperationException("Test image store is full."); }
        objects[key] = webp.ToArray(); return Task.CompletedTask;
    }
    public Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken) => Task.FromResult(objects.TryGetValue(key, out var bytes) ? bytes.ToArray() : null);
    public Task DeleteAsync(string key, CancellationToken cancellationToken) { objects.TryRemove(key, out _); return Task.CompletedTask; }
}
