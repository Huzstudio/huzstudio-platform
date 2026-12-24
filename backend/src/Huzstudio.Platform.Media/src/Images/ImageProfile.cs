namespace Huzstudio.Platform.Media;

public sealed record ImageProfile(int MaximumInputBytes, int MaximumInputDimension, long MaximumPixels,
    int MaximumOutputDimension, int MaximumOutputBytes, int Quality)
{
    public static ImageProfile Avatar { get; } = new(8 * 1024 * 1024, 4096, 4096L * 4096, 512, 262144, 80);
}
