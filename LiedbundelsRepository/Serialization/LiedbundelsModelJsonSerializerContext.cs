using GKU.DigitaleLiturgie.Models;
using System.Text.Json.Serialization;

namespace GKU.DigitaleLiturgie.LiedbundelsRepository.Serialization;

[JsonSerializable(typeof(LiedbundelModel))]
internal partial class LiedbundelsModelJsonSerializerContext : JsonSerializerContext
{
}
