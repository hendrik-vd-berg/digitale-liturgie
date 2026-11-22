using System.Text.Json.Serialization;
using GKU.PortaalApi.Dto;

namespace GKU.PortaalApi.Serialization;

[JsonSerializable(typeof(DateDto))]
internal partial class DateDtoJsonSerializerContext : JsonSerializerContext
{
}
