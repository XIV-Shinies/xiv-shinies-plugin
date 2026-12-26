using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace XIVShinies.SyncPlugin.Api;

/// <summary>Writes a <see cref="CruciblePickedPet"/> as its bare <c>XBMPet</c> row id, or as null.</summary>
/// <remarks>Write-only: requests are written, never read back.</remarks>
public sealed class CruciblePickedPetConverter : JsonConverter<CruciblePickedPet>
{
    /// <inheritdoc />
    public override CruciblePickedPet Read(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        throw new NotSupportedException("A picked familiar is only ever written.");

    /// <inheritdoc />
    public override void Write(
        Utf8JsonWriter writer, CruciblePickedPet value, JsonSerializerOptions options)
    {
        if (value.PetId is { } petId)
            writer.WriteNumberValue(petId);
        else
            writer.WriteNullValue();
    }
}
