namespace Huzstudio.Platform.Media;

public sealed record ImageProcessingResult(byte[]? Content, bool IsBusy)
{
    public override string ToString() => nameof(ImageProcessingResult);
}
