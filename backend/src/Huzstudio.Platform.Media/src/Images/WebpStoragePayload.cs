using SkiaSharp;

namespace Huzstudio.Platform.Media;

internal static class WebpStoragePayload
{
    internal static void Validate(byte[] bytes)
    {
        if (bytes.Length is 0 or > 4194304) { throw new InvalidOperationException("Image storage accepts bounded WebP payloads only."); }
        using var codec = SKCodec.Create(new MemoryStream(bytes, writable: false));
        if (codec is null || codec.EncodedFormat != SKEncodedImageFormat.Webp || codec.FrameCount > 1)
        { throw new InvalidOperationException("Image storage accepts normalized WebP payloads only."); }
    }
}
