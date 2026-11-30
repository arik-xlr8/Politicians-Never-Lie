using System.Text.Json;
using System.Text.RegularExpressions;

namespace PoliticalAI.Commander;

// Argument policy is NOT authentication: LiveEndpoints authenticates the session,
// and LiveToolContext validates the current revision on every production invocation.
// Legacy mock names remain for pre-M1 regression fixtures only; no production MCP
// registration exposes those names, and Commander intersects this list with discovery.
// Never accept a player ID, session credentials, or an MCP URL from the model.
public static class CommanderToolPolicy
{
    public static bool IsAllowed(string name) => name is
        "get_player_budget" or "get_player_overall" or "get_city_intelligence" or "search_game_knowledge" || PoliticalAI.Live.LiveEndpoints.Tools.Contains(name);

    public static Dictionary<string, object?> Validate(
        string name, JsonElement schema, JsonElement arguments)
    {
        if (!IsAllowed(name))
            throw new CommanderException("tool_not_allowed", "The model requested an unavailable or unauthorized tool.");

        // Pin the supported schema shape and fail closed on schema evolution. These
        // Phase 1 tools have only flat string parameters; do not silently ignore
        // future schema constraints or authorization-related parameters.
        string[] expected = name switch
        {
            "get_city_intelligence" => ["cityName"],
            "search_game_knowledge" => ["query"],
            _ => []
        };
        if (schema.ValueKind != JsonValueKind.Object ||
            !schema.TryGetProperty("type", out var type) || type.GetString() != "object" ||
            !schema.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object ||
            !properties.EnumerateObject().Select(p => p.Name).Order().SequenceEqual(expected.Order()))
            throw SchemaChanged();

        foreach (var keyword in schema.EnumerateObject())
        {
            if (keyword.Name is not ("type" or "properties" or "required" or "additionalProperties" or "$schema" or "description" or "title"))
                throw SchemaChanged();
        }
        if (schema.TryGetProperty("additionalProperties", out var extra) &&
            extra.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw SchemaChanged();

        string[] required = [];
        if (schema.TryGetProperty("required", out var requiredJson))
        {
            if (requiredJson.ValueKind != JsonValueKind.Array || requiredJson.EnumerateArray().Any(x => x.ValueKind != JsonValueKind.String))
                throw SchemaChanged();
            required = requiredJson.EnumerateArray().Select(x => x.GetString()!).ToArray();
        }
        if (!required.Order().SequenceEqual(expected.Order())) throw SchemaChanged();

        foreach (var property in properties.EnumerateObject())
        {
            if (property.Value.ValueKind != JsonValueKind.Object ||
                !property.Value.TryGetProperty("type", out var propertyType) || propertyType.GetString() != "string" ||
                property.Value.EnumerateObject().Any(p => p.Name is not ("type" or "description" or "title")))
                throw SchemaChanged();
        }

        if (arguments.ValueKind == JsonValueKind.Object &&
            arguments.EnumerateObject().Any(p => !expected.Contains(p.Name, StringComparer.Ordinal)))
            throw new CommanderException("tool_scope_violation", "The tool does not accept player selectors or other additional arguments.");

        if (arguments.ValueKind != JsonValueKind.Object ||
            !arguments.EnumerateObject().Select(p => p.Name).Order().SequenceEqual(expected.Order()))
            throw new CommanderException("invalid_tool_arguments", "Tool arguments do not match the discovered MCP schema.");

        var validated = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var arg in arguments.EnumerateObject())
        {
            if (arg.Value.ValueKind != JsonValueKind.String)
                throw new CommanderException("invalid_tool_arguments", $"{arg.Name} must be a string.");
            string value = arg.Value.GetString()!;
            if (name == "search_game_knowledge")
            {
                if (string.IsNullOrWhiteSpace(value) || value.Length > PoliticalAI.Retrieval.KnowledgeIndex.MaxQueryLength)
                    throw new CommanderException("invalid_tool_arguments", "query must contain 1-500 characters.");
                validated.Add(arg.Name, value);
                continue;
            }
            if (string.IsNullOrWhiteSpace(value) || value.Length > 100 ||
                !Regex.IsMatch(value, @"^[\p{L}\p{M}\p{N} '\-]+$", RegexOptions.CultureInvariant))
                throw new CommanderException("invalid_tool_arguments", "cityName must contain 1-100 characters using letters, numbers, spaces, apostrophes or hyphens.");
            validated.Add(arg.Name, value);
        }
        return validated;
    }

    private static CommanderException SchemaChanged() => new(
        "unsupported_tool_schema", "An MCP tool schema changed. Review the Commander allowlist before using it.");
}
