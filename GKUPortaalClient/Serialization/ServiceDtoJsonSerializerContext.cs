using System.Text.Json.Serialization;
using GKU.PortaalApi.Dto;

namespace GKU.PortaalApi.Serialization;

[JsonSerializable(typeof(ServiceDto))]
internal partial class ServiceDtoJsonSerializerContext : JsonSerializerContext
{
}
