using System.Text.Json.Serialization;
using GKU.DigitaleLiturgie.LiedbundelsRepository.Models;

namespace GKU.DigitaleLiturgie.LiedbundelsRepository.Serialization;

[JsonSerializable(typeof(LiedbundelModel))]
internal partial class LiedbundelsModelJsonSerializerContext : JsonSerializerContext
{
}
