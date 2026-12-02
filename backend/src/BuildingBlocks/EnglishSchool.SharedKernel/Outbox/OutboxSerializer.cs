using System.Text.Json;
using EnglishSchool.SharedKernel.Events;

namespace EnglishSchool.SharedKernel.Outbox;

/// <summary>Turns integration events into outbox payloads and back.</summary>
internal static class OutboxSerializer
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string TypeName(Type type) => $"{type.FullName}, {type.Assembly.GetName().Name}";

    public static string Serialize(IIntegrationEvent integrationEvent) =>
        JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), JsonOptions);

    /// <summary>
    /// Resolves the stored type name and deserialises the payload. Only <see cref="IIntegrationEvent"/> types are
    /// accepted, so a tampered row cannot make us instantiate an arbitrary type.
    /// </summary>
    public static IIntegrationEvent Deserialize(string typeName, string payload)
    {
        var type = Type.GetType(typeName, throwOnError: false)
            ?? throw new InvalidOperationException($"Unknown integration event type '{typeName}'.");

        if (!typeof(IIntegrationEvent).IsAssignableFrom(type))
        {
            throw new InvalidOperationException($"Type '{typeName}' is not an integration event.");
        }

        return (IIntegrationEvent)(JsonSerializer.Deserialize(payload, type, JsonOptions)
            ?? throw new InvalidOperationException($"Payload for '{typeName}' deserialised to null."));
    }
}
