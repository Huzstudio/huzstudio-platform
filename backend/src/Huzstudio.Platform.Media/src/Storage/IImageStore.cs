namespace Huzstudio.Platform.Media;

public interface IImageStore
{
    bool Available { get; }
    Task PutAsync(string key, byte[] webp, CancellationToken cancellationToken);
    Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken);
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
