namespace GKU.PortaalApi.Dto;

public record ServiceDto(int? Id, DayDto? Day, DateTimeOffset? DateTime, TimeDto? Time, int? ChurchId, ChurchDto? Church, PreacherDto? Preacher, OrganistDto? Organist, string? Description, string? ScriptureReading, string? ScriptureText, string? Theme, string? Notes, bool? DownloadAvailable, string? DownloadPath, string? StreamPath, string? YoutubeId, string? YoutubeUrl, ICollection<SongDto>? Songs, int? DayId = null);
