namespace Huzstudio.Platform.Media;

internal sealed class UnavailableImageStore : IImageStore
{
    public bool Available => false;
    public Task PutAsync(string key, byte[] webp, CancellationToken cancellationToken) => throw new InvalidOperationException("R2 storage is not configured.");
    public Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken) => throw new InvalidOperationException("R2 storage is not configured.");
    public Task DeleteAsync(string key, CancellationToken cancellationToken) => throw new InvalidOperationException("R2 storage is not configured.");
}
