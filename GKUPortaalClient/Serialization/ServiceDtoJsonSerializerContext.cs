using GKU.PortaalApi.Dto;
using System.Text.Json.Serialization;

namespace GKU.PortaalApi.Serialization;

[JsonSerializable(typeof(ServiceDto))]
internal partial class ServiceDtoJsonSerializerContext : JsonSerializerContext
{
}
