using SkiaSharp;

namespace Huzstudio.Platform.Media;

public static class WebpImageProcessor
{
    public static byte[]? Normalize(string? input, ImageProfile profile)
    {
        if (profile.MaximumInputBytes is < 1 or > 16777216 || profile.MaximumInputDimension is < 1 or > 8192
            || profile.MaximumPixels is < 1 or > 67108864 || profile.MaximumOutputDimension is < 1 or > 2048
            || profile.MaximumOutputBytes is < 1 or > 4194304 || profile.Quality is < 1 or > 100)
        { throw new ArgumentOutOfRangeException(nameof(profile)); }
        if (input is null || input.Length > profile.MaximumInputBytes * 4L / 3 + 4) { return null; }
        byte[] bytes;
        try { bytes = Convert.FromBase64String(input); }
        catch (FormatException) { return null; }
        if (bytes.Length == 0 || bytes.Length > profile.MaximumInputBytes) { return null; }
        using var stream = new MemoryStream(bytes);
        using var codec = SKCodec.Create(stream);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Webp)
            || codec.FrameCount > 1 || codec.Info.Width < 1 || codec.Info.Height < 1 || codec.Info.Width > profile.MaximumInputDimension || codec.Info.Height > profile.MaximumInputDimension
            || (long)codec.Info.Width * codec.Info.Height > profile.MaximumPixels) { return null; }
        using var bitmap = new SKBitmap(new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success) { return null; }
        bool rotated = codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        int orientedWidth = rotated ? bitmap.Height : bitmap.Width, orientedHeight = rotated ? bitmap.Width : bitmap.Height;
        int width = Math.Min(profile.MaximumOutputDimension, orientedWidth), height = Math.Max(1, (int)((double)orientedHeight * width / orientedWidth));
        if (height > profile.MaximumOutputDimension) { width = Math.Max(1, width * profile.MaximumOutputDimension / height); height = profile.MaximumOutputDimension; }
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        if (surface is null) { return null; }
        surface.Canvas.Clear(SKColors.Transparent);
        using var image = SKImage.FromBitmap(bitmap);
        var canvas = surface.Canvas;
        canvas.Scale((float)width / orientedWidth, (float)height / orientedHeight);
        switch (codec.EncodedOrigin)
        {
            case SKEncodedOrigin.TopRight: canvas.Translate(bitmap.Width, 0); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.BottomRight: canvas.Translate(bitmap.Width, bitmap.Height); canvas.RotateDegrees(180); break;
            case SKEncodedOrigin.BottomLeft: canvas.Translate(0, bitmap.Height); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop: canvas.Translate(bitmap.Height, 0); canvas.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: canvas.Translate(bitmap.Height, bitmap.Width); canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.LeftBottom: canvas.Translate(0, bitmap.Width); canvas.RotateDegrees(270); break;
        }
        canvas.DrawImage(image, new SKRect(0, 0, bitmap.Width, bitmap.Height), new SKSamplingOptions(SKFilterMode.Linear));
        using var snapshot = surface.Snapshot();
        using var encoded = snapshot.Encode(SKEncodedImageFormat.Webp, profile.Quality);
        return encoded is not null && encoded.Size <= profile.MaximumOutputBytes ? encoded.ToArray() : null;
    }
}
