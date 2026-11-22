using System.Globalization;
using System.Text;
using System.Text.Json;
using GKU.PortaalApi;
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
    public string? DownloadBestandsnaam => Dienst is null ? null : BrailleHtmlBuilder.CreateFileName(Dienst.KerkNaam ?? KerkNaam, Dienst.Tijdstip);

    public async Task<IActionResult> OnGetAsync(string? kerk, int? id)
    {
        Kerk? geselecteerdeKerk = null;
        if (id.HasValue)
        {
            if (id <= 0) return NotFound();
            KerkNaam = "dienst uit het verleden";
        }
        else
        {
            if (!Enum.TryParse<Kerk>(kerk, true, out var parsedKerk) || !Enum.IsDefined(parsedKerk))
            {
                return NotFound();
            }

            geselecteerdeKerk = parsedKerk;
            KerkNaam = parsedKerk == Kerk.Poort ? "De Poort" : parsedKerk.ToString();
        }

        var cancellationToken = HttpContext.RequestAborted;
        try
        {
            Dienst = id.HasValue
                ? await dienstService.CreateAsync(id.Value, cancellationToken)
                : await dienstService.CreateAsync(geselecteerdeKerk!.Value, cancellationToken);
            if (id.HasValue) KerkNaam = Dienst.KerkNaam ?? KerkNaam;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or OperationCanceledException)
        {
            logger.LogError(exception, "Kon liturgie voor kerk {Kerk} of dienst {ServiceId} niet ophalen", geselecteerdeKerk, id);
            Foutmelding = "De liturgie kan op dit moment niet worden opgehaald. Probeer het later opnieuw.";
        }

        return Page();
    }

    public async Task<IActionResult> OnGetDownloadAsync(string? kerk, int? id, bool open = false)
    {
        var result = await OnGetAsync(kerk, id);
        if (result is not PageResult || Dienst is null) return result;

        var bestandsnaamKerk = Dienst.KerkNaam ?? KerkNaam;
        var inhoud = BrailleHtmlBuilder.Build(Dienst, bestandsnaamKerk, TijdstipTekst);
        var bytes = Encoding.UTF8.GetBytes(inhoud);
        return open
            ? File(bytes, "text/html; charset=utf-8")
            : File(bytes, "text/html; charset=utf-8", BrailleHtmlBuilder.CreateFileName(bestandsnaamKerk, Dienst.Tijdstip));
    }
}
