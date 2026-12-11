using System.Text.Json.Serialization;

namespace RhythmBase.Global.Serialization;

/// <summary>
/// Source-generated JSON metadata for primitive values stored as
/// <see cref="System.Text.Json.JsonElement"/> instances by format upgraders.
/// </summary>
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(bool))]
public sealed partial class PrimitiveJsonSerializerContext : JsonSerializerContext
{
}
