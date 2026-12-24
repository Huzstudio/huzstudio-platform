namespace Huzstudio.Platform.Media;

public sealed class ImageProcessor : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    public async Task<ImageProcessingResult> TryProcessAsync(string? input, ImageProfile profile, CancellationToken cancellationToken)
    {
        if (!await gate.WaitAsync(0, cancellationToken)) { return new(null, true); }
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            byte[]? output = WebpImageProcessor.Normalize(input, profile);
            cancellationToken.ThrowIfCancellationRequested(); return new(output, false);
        }
        finally { gate.Release(); }
    }
    public void Dispose() => gate.Dispose();
}
