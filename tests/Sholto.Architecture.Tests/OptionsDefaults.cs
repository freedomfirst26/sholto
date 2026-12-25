using System.Collections;
using System.Globalization;
using System.Reflection;

namespace Sholto.Architecture.Tests;

/// <summary>Writes out the values an options class starts with, one line for each property:
/// <c>Namespace.XOptions.Property = value</c>.</summary>
public sealed class OptionsDefaults
{
    private const int MaxDepth = 4;

    /// <summary>The lines for every options class among <paramref name="types"/> that can be made without arguments, sorted.</summary>
    public IReadOnlyList<string> Of(IEnumerable<Type> types) =>
        types.Where(IsOptionsClass).SelectMany(Lines).Order(StringComparer.Ordinal).ToList();

    private bool IsOptionsClass(Type type) =>
        type is { IsClass: true, IsAbstract: false, IsNested: false } && type.Name.EndsWith("Options", StringComparison.Ordinal)
        && type.GetConstructor(Type.EmptyTypes) is not null;

    private IEnumerable<string> Lines(Type type)
    {
        var options = Activator.CreateInstance(type)!;
        return Properties(type).Select(property => $"{type.FullName}.{property.Name} = {Describe(property.GetValue(options), 0)}");
    }

    private IEnumerable<PropertyInfo> Properties(Type type) =>
        type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(property => property.CanRead && property.GetIndexParameters().Length == 0);

    private string Describe(object? value, int depth) => value switch
    {
        null => "null",
        string text => $"\"{text}\"",
        TimeSpan time => time.ToString("c", CultureInfo.InvariantCulture),
        Enum or bool => value.ToString()!,
        IFormattable number when value.GetType().IsPrimitive || value is decimal => number.ToString(null, CultureInfo.InvariantCulture),
        // A dictionary has no order of its own, so its entries are sorted.
        IDictionary map => "{" + string.Join(", ", map.Keys.Cast<object>().Select(key => $"{Describe(key, depth + 1)}: {Describe(map[key], depth + 1)}").Order(StringComparer.Ordinal)) + "}",
        IEnumerable items => "[" + string.Join(", ", items.Cast<object?>().Select(item => Describe(item, depth + 1))) + "]",
        _ when depth < MaxDepth && Properties(value.GetType()).ToList() is { Count: > 0 } parts =>
            "{" + string.Join(", ", parts.Select(part => $"{part.Name}: {Describe(part.GetValue(value), depth + 1)}")) + "}",
        _ => value.GetType().Name,
    };
}
