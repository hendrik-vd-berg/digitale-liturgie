using GKU.DigitaleLiturgie.WebApp.Models;
using GKU.DigitaleLiturgie.Models;
using GKU.PortaalApi.Dto;
using GKU.PortaalApi.Services;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public class DienstService(ILogger<DienstService> logger, ApiClient portaalApiClient, DienstModelFactory dienstModelFactory)
{
	public async Task<DienstModel> CreateAsync(Kerk kerk)
	{
		logger.LogInformation("Ophalen van dienstgegevens van kerk {kerk}", kerk);
		var churchDashDto = await portaalApiClient.GetAsync(kerk);
		return await dienstModelFactory.CreateAsync(churchDashDto);
	}

    public async Task<DienstModel> CreateAsync(int id)
    {
        logger.LogInformation("Ophalen van dienstgegevens van dienst {id}", id);
        var churchDashDto = await portaalApiClient.GetServiceByIdAsync(id);
        return await dienstModelFactory.CreateAsync(churchDashDto);
    }

    public async Task<DienstModel[]> FindAsync(Kerk kerk, int year, int month)
    {
        DateTime dateFrom = new(year, month, 1);
        var dateTo = dateFrom.AddMonths(1).AddDays(-1);
        logger.LogInformation("Ophalen van dienstgegevens van kerk {kerk} voor {year}-{month}", kerk, year, month);
        var dateDtos = await portaalApiClient.GetDaysAsync(kerk, DateOnly.FromDateTime(dateFrom), DateOnly.FromDateTime(dateTo));
        List<DienstModel> result = [];
        foreach (var dateDto in dateDtos)
        {
            foreach (var serviceDto in dateDto.Services ?? [])
            {                
                var dienstModel = await dienstModelFactory.CreateAsync(serviceDto, false);
                dienstModel.Tijdstip = CreateDateTime(dateDto.Date, serviceDto.Time);
                result.Add(dienstModel);
            }
        }
        return result.ToArray();
    }

    private static DateTimeOffset? CreateDateTime(DateTimeOffset? date, TimeDto? time)
    {
        if (date.HasValue && time is not null && time!.Hours.HasValue && time!.Minutes.HasValue && time!.Seconds.HasValue)
        {
            return new(new DateTime(date.Value.Year, date.Value.Month, date.Value.Day, time!.Hours.Value, time!.Minutes.Value, time!.Seconds.Value));
        }
        return default;
    }
}