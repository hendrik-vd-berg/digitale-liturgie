using System.Globalization;
using System.Text.Json;
using GKU.DigitaleLiturgie.Models;
using GKU.DigitaleLiturgie.WebApp.Models;
using GKU.DigitaleLiturgie.WebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GKU.DigitaleLiturgie.WebApp.Pages;

public class ZoekModel(DienstService dienstService, ILogger<ZoekModel> logger) : PageModel
{
    private static readonly TimeZoneInfo KerkTijdzone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Amsterdam");

    public Kerk? GeselecteerdeKerk { get; private set; }
    public int Jaar { get; private set; }
    public int Maand { get; private set; }
    public DienstModel[] Diensten { get; private set; } = [];
    public string? Foutmelding { get; private set; }
    public string MaandNaam => CultureInfo.GetCultureInfo("nl-NL").DateTimeFormat.GetMonthName(Maand);

    public async Task<IActionResult> OnGetAsync(Kerk? kerk, int? jaar, int? maand)
    {
        GeselecteerdeKerk = kerk;
        var vandaag = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, KerkTijdzone);
        Jaar = jaar ?? vandaag.Year;
        Maand = maand ?? vandaag.Month;
        if (Maand is < 1 or > 12 || Jaar is < 1 or > 9999 || kerk is not null && !Enum.IsDefined(kerk.Value))
        {
            return BadRequest();
        }

        if (kerk is null) return Page();

        var cancellationToken = HttpContext.RequestAborted;
        try
        {
            Diensten = await dienstService.FindAsync(kerk.Value, Jaar, Maand, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            logger.LogError(exception, "Kon diensten uit het verleden voor {Kerk} in {Jaar}-{Maand} niet ophalen", kerk, Jaar, Maand);
            Foutmelding = "De diensten uit het verleden kunnen op dit moment niet worden opgehaald. Probeer het later opnieuw.";
        }

        return Page();
    }
}
