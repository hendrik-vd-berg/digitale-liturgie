using System.Text.Json.Serialization;
using GKU.PortaalApi.Dto;

namespace GKU.PortaalApi.Serialization;

[JsonSerializable(typeof(AnnouncementDto[]))]
internal partial class AnnouncementDtoJsonSerializerContext : JsonSerializerContext
{
}
