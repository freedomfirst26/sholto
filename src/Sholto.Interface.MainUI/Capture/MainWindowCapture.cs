using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.Composition;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.MainUI.Capture;

/// <summary>Answers <see cref="CaptureMainWindow"/> with the compositor's own picture of the window's visual tree. The
/// compositor draws it on its render thread, where the waveforms' custom drawing belongs (a <c>RenderTargetBitmap</c>
/// would run that on the UI thread, at the same time as the live frame). The PNG is encoded on the thread pool.</summary>
public sealed class MainWindowCapture(Func<Window?> window) : IQueryHandler<CaptureMainWindow, Task<WindowPicture?>>
{
    private readonly Func<Window?> _window = window;

    public Task<WindowPicture?> Handle(in CaptureMainWindow query) =>
        _window() is { IsVisible: true } window && ElementComposition.GetElementVisual(window) is { } visual
            ? CaptureAsync(visual, window.RenderScaling)
            : Task.FromResult<WindowPicture?>(null);

    private async Task<WindowPicture?> CaptureAsync(CompositionVisual visual, double scaling)
    {
        using var picture = await visual.Compositor.CreateCompositionVisualSnapshot(visual, scaling).ConfigureAwait(false);
        return await Task.Run(() =>
        {
            using var png = new MemoryStream();
            picture.Save(png, PngBitmapEncoderOptions.Default);
            return new WindowPicture(png.ToArray(), picture.PixelSize.Width, picture.PixelSize.Height);
        }).ConfigureAwait(false);
    }
}
