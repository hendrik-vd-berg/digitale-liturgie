using GKU.DigitaleLiturgie.Models;
using GKU.DigitaleLiturgie.WebApp.Models;
using GKU.PortaalApi.Dto;
using GKU.PortaalApi.Services;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public sealed class DienstService(
    ILogger<DienstService> logger,
    IPortaalApiClient portaalApiClient,
    DienstModelFactory dienstModelFactory)
{
    private static readonly TimeZoneInfo KerkTijdzone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");

    public async Task<DienstModel> CreateAsync(Kerk kerk, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateKerk(kerk);
        logger.LogInformation("Ophalen van actuele dienst voor kerk {Kerk}", kerk);
        var serviceDto = await portaalApiClient.GetAsync(kerk, cancellationToken);
        var dienst = await dienstModelFactory.CreateAsync(serviceDto, cancellationToken);
        await AddAnnouncementsAsync(serviceDto, dienst, cancellationToken);
        return dienst;
    }

    public async Task<DienstModel> CreateAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        logger.LogInformation("Ophalen van dienst {ServiceId}", id);
        var serviceDto = await portaalApiClient.GetServiceByIdAsync(id, cancellationToken);
        var dienst = await dienstModelFactory.CreateAsync(serviceDto, cancellationToken);
        dienst.Tijdstip ??= CreateDateTime(serviceDto.Day?.Date, serviceDto.Time);
        return dienst;
    }

    private async Task AddAnnouncementsAsync(ServiceDto serviceDto, DienstModel dienst, CancellationToken cancellationToken)
    {
        if (serviceDto.DayId is not int dayId || serviceDto.ChurchId is not int churchId || !Enum.IsDefined(typeof(Kerk), churchId))
        {
            return;
        }

        try
        {
            var announcements = await portaalApiClient.GetAnnouncementsTodayAsync((Kerk)churchId, cancellationToken);
            foreach (var announcement in announcements.Where(announcement => announcement.DayId == dayId))
            {
                dienst.Afkondigingen.Add(announcement);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or System.Text.Json.JsonException or OperationCanceledException)
        {
            logger.LogWarning(exception, "Afkondigingen voor kerk-ID {ChurchId} konden niet worden opgehaald", churchId);
            dienst.AfkondigingenNietBeschikbaar = true;
        }
    }

    public async Task<DienstModel[]> FindAsync(Kerk kerk, int year, int month, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ValidateKerk(kerk);
        var startDate = new DateOnly(year, month, 1);
        var endDate = startDate.AddDays(DateTime.DaysInMonth(year, month) - 1);
        logger.LogInformation("Ophalen van diensten voor kerk {Kerk} van {StartDate} tot {EndDate}", kerk, startDate, endDate);

        var days = await portaalApiClient.GetDaysAsync(kerk, startDate, endDate, cancellationToken);
        var result = new List<DienstModel>();
        foreach (var day in days)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var serviceDto in day.Services ?? [])
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (serviceDto is null || serviceDto.Id is not > 0)
                {
                    logger.LogWarning("Ongeldige dienstverwijzing in de dagenlijst van {Kerk} op {Datum}", kerk, day.Date);
                    continue;
                }

                var dienst = dienstModelFactory.CreateSummary(serviceDto);
                dienst.Tijdstip = CreateDateTime(day.Date, serviceDto.Time);
                result.Add(dienst);
            }
        }

        return [.. result.OrderBy(dienst => dienst.Tijdstip ?? DateTimeOffset.MaxValue)];
    }

    private static void ValidateKerk(Kerk kerk)
    {
        if (!Enum.IsDefined(typeof(Kerk), kerk))
        {
            throw new ArgumentOutOfRangeException(nameof(kerk), kerk, "Onbekend kerkgebouw.");
        }
    }

    private static DateTimeOffset? CreateDateTime(DateTimeOffset? date, TimeDto? time)
    {
        if (date is null || time?.Hours is not int hours || time.Minutes is not int minutes)
        {
            return null;
        }

        var seconds = time.Seconds ?? 0;
        if (hours is < 0 or > 23 || minutes is < 0 or > 59 || seconds is < 0 or > 59)
        {
            return null;
        }

        var localTime = new DateTime(date.Value.Year, date.Value.Month, date.Value.Day, hours, minutes, seconds, DateTimeKind.Unspecified);
        if (KerkTijdzone.IsInvalidTime(localTime)) return null;
        return new DateTimeOffset(localTime, KerkTijdzone.GetUtcOffset(localTime));
    }
}
