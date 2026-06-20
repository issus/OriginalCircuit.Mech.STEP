using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Render;

/// <summary>A simple 8-bit RGBA raster image that can be saved as PNG (pure managed).</summary>
public sealed class Image
{
    /// <summary>Creates an image filled with <paramref name="background"/>.</summary>
    public Image(int width, int height, Rgba background = default)
    {
        Width = width;
        Height = height;
        Pixels = new byte[width * height * 4];
        byte r = ToByte(background.R), g = ToByte(background.G), b = ToByte(background.B), a = ToByte(background.A);
        for (int i = 0; i < Pixels.Length; i += 4)
        {
            Pixels[i] = r;
            Pixels[i + 1] = g;
            Pixels[i + 2] = b;
            Pixels[i + 3] = a;
        }
    }

    /// <summary>Image width in pixels.</summary>
    public int Width { get; }

    /// <summary>Image height in pixels.</summary>
    public int Height { get; }

    /// <summary>Raw RGBA bytes, row-major, 4 bytes per pixel.</summary>
    public byte[] Pixels { get; }

    /// <summary>Sets a pixel (no bounds checking beyond the image rectangle).</summary>
    public void SetPixel(int x, int y, double r, double g, double b, double a = 1.0)
    {
        if ((uint)x >= (uint)Width || (uint)y >= (uint)Height)
        {
            return;
        }

        int i = ((y * Width) + x) * 4;
        Pixels[i] = ToByte(r);
        Pixels[i + 1] = ToByte(g);
        Pixels[i + 2] = ToByte(b);
        Pixels[i + 3] = ToByte(a);
    }

    /// <summary>Encodes the image as PNG bytes.</summary>
    public byte[] ToPng() => PngEncoder.Encode(this);

    /// <summary>Saves the image to a PNG file.</summary>
    public void SavePng(string path) => File.WriteAllBytes(path, ToPng());

    private static byte ToByte(double v) => (byte)System.Math.Clamp((int)System.Math.Round(v * 255), 0, 255);
}
