using Avalonia.Controls;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.Controls.Modal;

/// <summary>See <see cref="IModalBlurFactory"/>.</summary>
public sealed class ModalBlurFactory(IOptions<ModalBlurOptions> options) : IModalBlurFactory
{
    private readonly IOptions<ModalBlurOptions> _options = options;

    public IModalBlur Create(Control content) => new ModalBlur(_options, content);
}
