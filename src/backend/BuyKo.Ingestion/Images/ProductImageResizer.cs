using SkiaSharp;

namespace BuyKo.Ingestion.Images;

/// <summary>A store's photo (JPEG, PNG, WebP…) as a WebP that fits a square, keeping its aspect ratio.</summary>
internal static class ProductImageResizer
{
    /// <exception cref="InvalidDataException">The bytes are not an image SkiaSharp can read.</exception>
    public static byte[] ToWebp(byte[] image, int maxSize, int quality)
    {
        using var original = SKBitmap.Decode(image) ?? throw new InvalidDataException("Not an image.");

        var scale = Math.Min(1.0, (double)maxSize / Math.Max(original.Width, original.Height));
        var width = Math.Max(1, (int)Math.Round(original.Width * scale));
        var height = Math.Max(1, (int)Math.Round(original.Height * scale));

        using var resized = scale < 1.0
            ? original.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKCubicResampler.Mitchell))
                ?? throw new InvalidDataException("The image could not be resized.")
            : original.Copy();
        using var data = resized.Encode(SKEncodedImageFormat.Webp, quality)
            ?? throw new InvalidDataException("The image could not be encoded as WebP.");
        return data.ToArray();
    }
}
