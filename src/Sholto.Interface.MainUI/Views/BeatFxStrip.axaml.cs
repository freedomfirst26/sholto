using System.ComponentModel;
using Avalonia.Controls;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Media;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The Beat FX strip in the sync strip; binds to an <see cref="IBeatFxStripViewModel"/>. The effect's glyph is
/// looked up here by the resource key the view model names.</summary>
public partial class BeatFxStrip : UserControl
{
    private IBeatFxStripViewModel? _viewModel;

    public BeatFxStrip()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as IBeatFxStripViewModel);
    }

    private void Attach(IBeatFxStripViewModel? viewModel)
    {
        if (_viewModel is not null) _viewModel.PropertyChanged -= OnViewModelChanged;
        _viewModel = viewModel;
        if (_viewModel is not null) _viewModel.PropertyChanged += OnViewModelChanged;
        ShowGlyph();
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IBeatFxStripViewModel.EffectGlyph)) ShowGlyph();
    }

    private void ShowGlyph()
    {
        var glyph = this.FindControl<Path>("EffectGlyph");
        if (glyph is null) return;
        glyph.Data = _viewModel is { EffectGlyph.Length: > 0 } vm && this.TryFindResource(vm.EffectGlyph, out var geometry)
            ? geometry as Geometry
            : null;
    }
}
