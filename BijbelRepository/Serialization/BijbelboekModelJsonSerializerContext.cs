using System.Text.Json.Serialization;
using GKU.DigitaleLiturgie.Models;

namespace GKU.DigitaleLiturgie.BijbelRepository.Serialization;

[JsonSerializable(typeof(BijbelboekModel))]
internal partial class BijbelboekModelJsonSerializerContext : JsonSerializerContext
{
}
