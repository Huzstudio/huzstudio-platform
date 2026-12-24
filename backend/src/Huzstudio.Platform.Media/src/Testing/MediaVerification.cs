using SkiaSharp;

namespace Huzstudio.Platform.Media;

public static class MediaVerification
{
    public static async Task VerifyAsync(IImageStore storage, CancellationToken cancellationToken)
    {
        if (storage is not R2ImageStore) { throw new InvalidOperationException("Explicit R2 mode is required for the external storage verification."); }
        using var bitmap = new SKBitmap(4096, 4096); bitmap.Erase(SKColors.SlateGray);
        using var image = SKImage.FromBitmap(bitmap); using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        byte[] webp = WebpImageProcessor.Normalize(Convert.ToBase64String(png.ToArray()), ImageProfile.Avatar)
            ?? throw new InvalidOperationException("Synthetic image optimization failed.");
        using var codec = SKCodec.Create(new MemoryStream(webp));
        if (codec.EncodedFormat != SKEncodedImageFormat.Webp || codec.Info.Width != 512 || codec.Info.Height != 512)
        { throw new InvalidOperationException("Synthetic image output did not match its profile."); }
        string key = "verification/" + Guid.NewGuid().ToString("N") + ".webp";
        try
        {
            await storage.PutAsync(key, webp, cancellationToken);
            byte[]? fetched = await storage.ReadAsync(key, cancellationToken);
            if (fetched is null || !fetched.SequenceEqual(webp)) { throw new InvalidOperationException("R2 roundtrip verification failed."); }
        }
        finally { await storage.DeleteAsync(key, CancellationToken.None); }
        if (await storage.ReadAsync(key, cancellationToken) is not null) { throw new InvalidOperationException("R2 verification cleanup failed."); }
        Console.WriteLine("R2 verified: synthetic 4096x4096 input optimized to 512x512 WebP; uploaded, read back and removed.");
    }
}
