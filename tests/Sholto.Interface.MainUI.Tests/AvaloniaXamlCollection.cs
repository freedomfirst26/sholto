namespace Sholto.Interface.MainUI.Tests;

/// <summary>
/// Avalonia parses reflection-binding paths into one process-wide list
/// (<c>BindingExpressionGrammar.s_pool</c>), which is safe only on a single UI thread, and since Avalonia 12
/// controls may only be touched from that thread. <c>xunit.runner.json</c> runs all tests on one thread;
/// the collection also keeps these classes in order should that ever change.
/// Classes in this collection run one at a time, and every test class that builds a XAML view
/// or a <c>Binding</c> must join it.
/// </summary>
[CollectionDefinition(Name)]
public sealed class AvaloniaXamlCollection
{
    public const string Name = "Avalonia XAML";
}
