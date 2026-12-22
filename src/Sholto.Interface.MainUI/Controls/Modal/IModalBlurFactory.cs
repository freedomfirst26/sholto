using Avalonia.Controls;

namespace Sholto.Interface.MainUI.Controls.Modal;

/// <summary>Builds the modal frost over the content root it is given.</summary>
public interface IModalBlurFactory
{
    IModalBlur Create(Control content);
}
