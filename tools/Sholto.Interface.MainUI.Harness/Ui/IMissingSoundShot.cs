namespace Sholto.Interface.MainUI.Harness.Ui;

/// <summary>Takes the picture of the window Sholto shows when its sound engine cannot be used.</summary>
internal interface IMissingSoundShot
{
    void Capture(string outPath);
}
