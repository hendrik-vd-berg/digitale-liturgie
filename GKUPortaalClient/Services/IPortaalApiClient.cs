using GKU.DigitaleLiturgie.Models;
using GKU.PortaalApi.Dto;

namespace GKU.PortaalApi.Services;

public interface IPortaalApiClient
{
    Task<ServiceDto> GetAsync(Kerk kerk, CancellationToken cancellationToken = default);
    Task<ServiceDto> GetServiceByIdAsync(int serviceId, CancellationToken cancellationToken = default);
    Task<AnnouncementDto[]> GetAnnouncementsTodayAsync(Kerk kerk, CancellationToken cancellationToken = default);
    Task<DateDto[]> GetDaysAsync(Kerk kerk, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken = default);
}
