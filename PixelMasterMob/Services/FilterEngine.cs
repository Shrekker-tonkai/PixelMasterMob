using SkiaSharp;
using System.Runtime.InteropServices;

namespace PixelMasterMob.Services;

public interface IFilter
{
    string Name { get; }
    void Apply(SKBitmap bitmap);
}

public static class MathHelper
{
    public static byte Clamp(float value)
    {
        return (byte)Math.Max(0, Math.Min(255, value));
    }
}


public class GrayScaleFilter : IFilter
{
    public string Name => "Ч/Б";
    public unsafe void Apply(SKBitmap bitmap)
    {
        byte* ptr = (byte*)bitmap.GetPixels().ToPointer();
        int pixels = bitmap.Width * bitmap.Height;

        for (int i = 0; i < pixels; i++)
        {
            byte b = ptr[0];
            byte g = ptr[1];
            byte r = ptr[2];

            byte gray = (byte)(0.299 * r + 0.587 * g + 0.114 * b);

            ptr[0] = gray;
            ptr[1] = gray;
            ptr[2] = gray;

            ptr += 4;
        }
    }
}

public class SepiaFilter : IFilter
{
    public string Name => "Сепия";
    public unsafe void Apply(SKBitmap bitmap)
    {
        byte* ptr = (byte*)bitmap.GetPixels().ToPointer();
        int pixels = bitmap.Width * bitmap.Height;

        for (int i = 0; i < pixels; i++)
        {
            byte b = ptr[0];
            byte g = ptr[1];
            byte r = ptr[2];

            float tr = 0.393f * r + 0.769f * g + 0.189f * b;
            float tg = 0.349f * r + 0.686f * g + 0.168f * b;
            float tb = 0.272f * r + 0.534f * g + 0.131f * b;

            ptr[2] = MathHelper.Clamp(tr);
            ptr[1] = MathHelper.Clamp(tg);
            ptr[0] = MathHelper.Clamp(tb);

            ptr += 4;
        }
    }
}

public class InvertFilter : IFilter
{
    public string Name => "Негатив";
    public unsafe void Apply(SKBitmap bitmap)
    {
        byte* ptr = (byte*)bitmap.GetPixels().ToPointer();
        int len = bitmap.Width * bitmap.Height;
        for (int i = 0; i < len; i++)
        {
            ptr[0] = (byte)(255 - ptr[0]);
            ptr[1] = (byte)(255 - ptr[1]);
            ptr[2] = (byte)(255 - ptr[2]);
            ptr += 4;
        }
    }
}

public class KernelFilter : IFilter
{
    public string Name { get; }
    private double[,] _kernel;

    public KernelFilter(string name, double[,] kernel)
    {
        Name = name;
        _kernel = kernel;
    }

    public void Apply(SKBitmap bitmap)
    {
        using var source = bitmap.Copy();
        unsafe
        {
            byte* srcPtr = (byte*)source.GetPixels().ToPointer();
            byte* dstPtr = (byte*)bitmap.GetPixels().ToPointer();
            int width = bitmap.Width;
            int height = bitmap.Height;
            int bytesPerPixel = 4;
            int stride = bitmap.RowBytes;

            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    double bSum = 0, gSum = 0, rSum = 0;

                    for (int ky = -1; ky <= 1; ky++)
                    {
                        for (int kx = -1; kx <= 1; kx++)
                        {
                            byte* pixel = srcPtr + ((y + ky) * stride) + ((x + kx) * bytesPerPixel);
                            double kVal = _kernel[ky + 1, kx + 1];

                            bSum += pixel[0] * kVal;
                            gSum += pixel[1] * kVal;
                            rSum += pixel[2] * kVal;
                        }
                    }

                    byte* dstPixel = dstPtr + (y * stride) + (x * bytesPerPixel);
                    dstPixel[0] = MathHelper.Clamp((float)bSum);
                    dstPixel[1] = MathHelper.Clamp((float)gSum);
                    dstPixel[2] = MathHelper.Clamp((float)rSum);
                }
            }
        }
    }
}

public class BatchProcessor
{
    public void ProcessFolder(string folderPath, IFilter filter)
    {
        if (!Directory.Exists(folderPath)) return;
        var files = Directory.GetFiles(folderPath, "*.jpg");
        foreach (var file in files)
        {
            using var bmp = SKBitmap.Decode(file);
            filter.Apply(bmp);
            using var image = SKImage.FromBitmap(bmp);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);
            using var stream = File.OpenWrite(file);
            data.SaveTo(stream);
        }
    }
}

public class WatermarkService
{
    public void DrawWatermark(SKBitmap bitmap, string text, int x, int y)
    {
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint
        {
            Color = SKColors.White.WithAlpha(128),
            TextSize = 40,
            IsAntialias = true,
            Typeface = SKTypeface.FromFamilyName("Arial", SKFontStyleWeight.Bold, SKFontStyleWidth.Normal, SKFontStyleSlant.Upright)
        };
        canvas.DrawText(text, x, y, paint);
    }
}