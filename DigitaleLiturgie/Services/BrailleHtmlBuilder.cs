using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using GKU.DigitaleLiturgie.WebApp.Models;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public static partial class BrailleHtmlBuilder
{
    public static string Build(DienstModel dienst, string kerkNaam, string? tijdstipTekst)
    {
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");
        html.AppendLine("<html lang=\"nl\">");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset=\"utf-8\">");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        html.AppendLine("<title>Liturgie voor brailleleesregel</title>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine("<main>");
        html.AppendLine("<h1>Liturgie voor brailleleesregel</h1>");
        html.AppendLine($"<p>{Encode(kerkNaam)}</p>");
        if (tijdstipTekst is not null)
        {
            html.AppendLine($"<p>Dienst {Encode(tijdstipTekst)}</p>");
        }

        html.AppendLine("<section>");
        html.AppendLine("<h2>Gegevens van de dienst</h2>");
        html.AppendLine("<dl>");
        AddField(html, "Voorganger", dienst.PredikantNaam);
        AddField(html, "Organist", dienst.OrganistNaam);
        AddField(html, "Thema", dienst.Thema);
        AddField(html, "Collecte", dienst.Collecte);
        AddField(html, "Schriftlezing", dienst.Schriftlezing);
        AddField(html, "Tekst", dienst.Tekst);
        html.AppendLine("</dl>");
        html.AppendLine("</section>");

        if (dienst.Afkondigingen.Count > 0)
        {
            html.AppendLine("<section>");
            html.AppendLine("<h2>Afkondigingen</h2>");
            foreach (var afkondiging in dienst.Afkondigingen)
            {
                html.AppendLine($"<h3>{Encode(string.IsNullOrWhiteSpace(afkondiging.Title) ? "Afkondiging" : afkondiging.Title)}</h3>");
                html.AppendLine($"<p>{Encode(afkondiging.Text ?? "")}</p>");
            }
            html.AppendLine("</section>");
        }

        html.AppendLine("<section>");
        html.AppendLine("<h2>Liturgie</h2>");
        html.AppendLine("<p>De volgorde van liederen en lezingen is bij benadering; de gegevens geven de exacte plek niet altijd aan.</p>");
        var liederen = dienst.Liederen.ToList();
        var lezingen = dienst.Lezingen.Concat(dienst.Teksten).ToList();
        foreach (var lied in liederen.Take(4)) AddOnderdeel(html, lied);
        if (lezingen.Count > 0)
        {
            html.AppendLine("<h3>Schriftlezingen en tekstgedeelten</h3>");
            foreach (var lezing in lezingen) AddOnderdeel(html, lezing, 4);
        }
        foreach (var lied in liederen.Skip(4)) AddOnderdeel(html, lied);
        if (liederen.Count == 0 && lezingen.Count == 0)
        {
            html.AppendLine("<p>De liturgieonderdelen konden niet worden weergegeven.</p>");
        }
        html.AppendLine("</section>");
        html.AppendLine("</main>");
        html.AppendLine("</body>");
        html.AppendLine("</html>");
        return html.ToString();
    }

    public static string CreateFileName(string kerkNaam, DateTimeOffset? tijdstip)
    {
        var slug = KerkNaamRegex().Replace(kerkNaam.ToLowerInvariant(), "-").Trim('-');
        return $"liturgie-{(slug.Length == 0 ? "kerk" : slug)}-{tijdstip?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "datum-onbekend"}.html";
    }

    private static void AddOnderdeel(StringBuilder html, LiturgieOnderdeelModel onderdeel, int headingLevel = 3)
    {
        html.AppendLine($"<h{headingLevel}>{Encode(onderdeel.Koptekst)}</h{headingLevel}>");
        foreach (var regel in onderdeel.Tekstregels)
        {
            var doorlopendeRegel = LineBreakRegex().Replace(regel, " ").Trim();
            html.AppendLine($"<p>{Encode(doorlopendeRegel)}</p>");
        }
    }

    private static void AddField(StringBuilder html, string label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        html.AppendLine($"<dt>{label}</dt><dd>{Encode(value)}</dd>");
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex KerkNaamRegex();

    [GeneratedRegex("[ \\t]*(?:\\r\\n|[\\r\\n])+[ \\t]*", RegexOptions.CultureInvariant)]
    private static partial Regex LineBreakRegex();
}
