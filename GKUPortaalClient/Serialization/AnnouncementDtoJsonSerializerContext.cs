using GKU.PortaalApi.Dto;
using System.Text.Json.Serialization;

namespace GKU.PortaalApi.Serialization;

[JsonSerializable(typeof(AnnouncementDto[]))]
internal partial class AnnouncementDtoJsonSerializerContext : JsonSerializerContext
{
}
