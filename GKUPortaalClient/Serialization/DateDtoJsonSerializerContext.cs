using GKU.PortaalApi.Dto;
using System.Text.Json.Serialization;

namespace GKU.PortaalApi.Serialization;

[JsonSerializable(typeof(DateDto))]
internal partial class DateDtoJsonSerializerContext : JsonSerializerContext
{
}
