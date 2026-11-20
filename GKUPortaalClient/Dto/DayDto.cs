namespace GKU.PortaalApi.Dto;

public record DayDto(DateTimeOffset Date, string? Description, string? Offertory, DateTimeOffset? CreationTime, DateTimeOffset? LastModificationTime);
