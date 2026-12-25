using System.Text.Json;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary>Checks a JSON value against the part of JSON Schema that <c>script.schema.json</c> uses. A keyword it does
/// not know throws, so a rule added to the schema can never be silently skipped.</summary>
internal sealed class JsonSchemaValidator(JsonElement schema)
{
    private readonly JsonElement _schema = schema;

    public IReadOnlyList<string> Validate(JsonElement value)
    {
        var errors = new List<string>();
        Check(_schema, value, "$", errors);
        return errors;
    }

    private void Check(JsonElement rule, JsonElement value, string path, List<string> errors)
    {
        foreach (var keyword in rule.EnumerateObject())
        {
            var arg = keyword.Value;
            switch (keyword.Name)
            {
                case "$schema" or "$defs" or "title":
                    break;
                case "$ref":
                    Check(_schema.GetProperty("$defs").GetProperty(arg.GetString()!["#/$defs/".Length..]), value, path, errors);
                    break;
                case "type":
                    if (!IsType(value, arg.GetString()!)) errors.Add($"{path}: expected {arg.GetString()}");
                    break;
                case "const":
                    if (value.GetRawText() != arg.GetRawText()) errors.Add($"{path}: expected {arg.GetRawText()}");
                    break;
                case "enum":
                    if (arg.EnumerateArray().All(a => a.GetRawText() != value.GetRawText()))
                        errors.Add($"{path}: {value.GetRawText()} is not one of {arg.GetRawText()}");
                    break;
                case "minimum":
                    if (value.ValueKind == JsonValueKind.Number && value.GetDouble() < arg.GetDouble()) errors.Add($"{path}: below {arg}");
                    break;
                case "maximum":
                    if (value.ValueKind == JsonValueKind.Number && value.GetDouble() > arg.GetDouble()) errors.Add($"{path}: above {arg}");
                    break;
                case "minItems":
                    if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() < arg.GetInt32()) errors.Add($"{path}: too few items");
                    break;
                case "maxItems":
                    if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() > arg.GetInt32()) errors.Add($"{path}: too many items");
                    break;
                case "items":
                    if (value.ValueKind != JsonValueKind.Array) break;
                    int index = 0;
                    foreach (var item in value.EnumerateArray()) Check(arg, item, $"{path}[{index++}]", errors);
                    break;
                case "required":
                    if (value.ValueKind != JsonValueKind.Object) break;
                    foreach (var name in arg.EnumerateArray())
                        if (!value.TryGetProperty(name.GetString()!, out _)) errors.Add($"{path}: missing {name.GetString()}");
                    break;
                case "properties":
                    if (value.ValueKind != JsonValueKind.Object) break;
                    foreach (var property in arg.EnumerateObject())
                        if (value.TryGetProperty(property.Name, out var member)) Check(property.Value, member, $"{path}.{property.Name}", errors);
                    break;
                case "additionalProperties":
                    CheckAdditional(rule, arg, value, path, errors);
                    break;
                case "oneOf":
                    CheckOneOf(arg, value, path, errors);
                    break;
                default:
                    throw new NotSupportedException($"Schema keyword '{keyword.Name}' is not supported by this validator.");
            }
        }
    }

    private void CheckAdditional(JsonElement rule, JsonElement additional, JsonElement value, string path, List<string> errors)
    {
        if (value.ValueKind != JsonValueKind.Object) return;
        bool hasNamed = rule.TryGetProperty("properties", out var named);
        foreach (var member in value.EnumerateObject())
        {
            if (hasNamed && named.TryGetProperty(member.Name, out _)) continue;
            if (additional.ValueKind == JsonValueKind.False) errors.Add($"{path}: unknown field {member.Name}");
            else Check(additional, member.Value, $"{path}.{member.Name}", errors);
        }
    }

    /// <summary>Exactly one alternative must pass. When none does, the nearest one's errors are reported.</summary>
    private void CheckOneOf(JsonElement alternatives, JsonElement value, string path, List<string> errors)
    {
        int passed = 0;
        List<string>? nearest = null;
        foreach (var alternative in alternatives.EnumerateArray())
        {
            var found = new List<string>();
            Check(alternative, value, path, found);
            if (found.Count == 0) passed++;
            else if (nearest is null || found.Count < nearest.Count) nearest = found;
        }
        if (passed == 1) return;
        errors.Add($"{path}: matches {passed} alternatives, expected 1");
        if (passed == 0 && nearest is not null) errors.AddRange(nearest);
    }

    private bool IsType(JsonElement value, string type) => type switch
    {
        "object" => value.ValueKind == JsonValueKind.Object,
        "array" => value.ValueKind == JsonValueKind.Array,
        "string" => value.ValueKind == JsonValueKind.String,
        "number" => value.ValueKind == JsonValueKind.Number,
        "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
        "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        _ => throw new NotSupportedException($"Schema type '{type}' is not supported by this validator."),
    };
}
