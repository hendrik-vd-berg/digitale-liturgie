using System.Globalization;
using System.Text.Json;
using GKU.DigitaleLiturgie.Models;
using GKU.DigitaleLiturgie.WebApp.Models;
using GKU.DigitaleLiturgie.WebApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GKU.DigitaleLiturgie.WebApp.Pages;

public class DienstPageModel(DienstService dienstService, ILogger<DienstPageModel> logger) : PageModel
{
    public DienstModel? Dienst { get; private set; }
    public string KerkNaam { get; private set; } = "";
    public string? Foutmelding { get; private set; }
    public string? TijdstipTekst => Dienst?.Tijdstip?.ToString("dddd d MMMM yyyy 'om' HH:mm", CultureInfo.GetCultureInfo("nl-NL"));

    public async Task<IActionResult> OnGetAsync(string kerk)
    {
        if (!Enum.TryParse<Kerk>(kerk, true, out var geselecteerdeKerk) || !Enum.IsDefined(typeof(Kerk), geselecteerdeKerk))
        {
            return NotFound();
        }

        KerkNaam = geselecteerdeKerk == Kerk.Poort ? "De Poort" : geselecteerdeKerk.ToString();

        try
        {
            Dienst = await dienstService.CreateAsync(geselecteerdeKerk);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogError(exception, "Kon de liturgie voor {Kerk} niet ophalen", geselecteerdeKerk);
            Foutmelding = "De liturgie kan op dit moment niet worden opgehaald. Probeer het later opnieuw.";
        }

        return Page();
    }
}
