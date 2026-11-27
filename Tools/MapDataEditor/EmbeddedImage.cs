using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace DoW4CastTool.MapDataEditor;

/// <summary>
/// Images embedded into the executable from Shared/Images (see the AvaloniaResource items of the project).
/// </summary>
public static class EmbeddedImage
{
    private const string RootUri = "avares://DoW4CastTool.MapDataEditor/Assets/";
    private const byte OpaqueAlpha = 128; // At least half opaque: a faint soft shadow is not part of the visible image.

    /// <summary>
    /// Loads the embedded image at the path under Shared/Images, e.g. `start_icon/base.png`.
    /// </summary>
    public static Bitmap Load(string path)
    {
        using var stream = AssetLoader.Open(new Uri(RootUri + path));

        return new Bitmap(stream);
    }

    /// <summary>
    /// Returns the bounds of the image's visible (at least half opaque) pixels, in pixels.
    /// The whole image if none is visible.
    /// </summary>
    public static Rect GetVisibleBounds(Bitmap image)
    {
        var width = image.PixelSize.Width;
        var height = image.PixelSize.Height;
        var stride = width * 4; // 4 bytes per pixel, alpha last (Bgra8888 or Rgba8888).
        var pixels = new byte[stride * height];

        var pinnedPixels = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            image.CopyPixels(new PixelRect(image.PixelSize), pinnedPixels.AddrOfPinnedObject(), pixels.Length, stride);
        }
        finally
        {
            pinnedPixels.Free();
        }

        var left = width;
        var top = height;
        var right = -1;
        var bottom = -1;
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                if (pixels[(y * stride) + (x * 4) + 3] < OpaqueAlpha)
                    continue;

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }

        return (right < 0)
            ? new Rect(0, 0, width, height)
            : new Rect(left, top, right - left + 1, bottom - top + 1);
    }
}
