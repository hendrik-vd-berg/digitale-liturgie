using GKU.DigitaleLiturgie.Models;
using System.Text.Json.Serialization;

namespace GKU.DigitaleLiturgie.BijbelRepository.Serialization;

[JsonSerializable(typeof(BijbelboekModel))]
internal partial class BijbelboekModelJsonSerializerContext : JsonSerializerContext
{
}
