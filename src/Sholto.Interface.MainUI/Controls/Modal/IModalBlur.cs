namespace Sholto.Interface.MainUI.Controls.Modal;

/// <summary>The frost over the window's content while a modal is open.</summary>
public interface IModalBlur
{
    /// <summary>Blur the content (true) or clear it (false).</summary>
    void SetActive(bool active);
}
