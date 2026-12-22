using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Sholto.Interface.MainUI.Tests.PixelReading;

internal static class RenderTargetBitmapExtensions
{
    /// <summary>The colour drawn at one pixel, its alpha dropped.</summary>
    public static Color At(this RenderTargetBitmap bitmap, int x, int y)
    {
        var native = Marshal.AllocHGlobal(4);
        try
        {
            bitmap.CopyPixels(new PixelRect(x, y, 1, 1), native, 4, 4);
            var px = new byte[4];
            Marshal.Copy(native, px, 0, 4);
            return Color.FromRgb(px[2], px[1], px[0]);   // BGRA
        }
        finally { Marshal.FreeHGlobal(native); }
    }
}
