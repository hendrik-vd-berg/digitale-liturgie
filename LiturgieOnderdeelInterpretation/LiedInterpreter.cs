using System.Globalization;
using System.Text.RegularExpressions;
using GKU.DigitaleLiturgie.Models;
using Microsoft.Extensions.Logging;

namespace GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;

public sealed partial class LiedInterpreter(ILogger<LiedInterpreter> logger)
{

    public Lied? Interpret(int liedType, int liedNummer, string? coupletten)
    {
        if (!Enum.IsDefined((LiedType)liedType) || liedType == (int)LiedType.Onbekend || liedNummer <= 0)
        {
            return null;
        }

        var lied = new Lied { Type = (LiedType)liedType, Nummer = liedNummer };
        if (string.IsNullOrWhiteSpace(coupletten))
        {
            return lied;
        }

        if (!TryParseCoupletten(coupletten, out var verwijzingen))
        {
            logger.LogWarning("Ongeldige coupletverwijzing {Coupletten} voor lied {LiedType} {LiedNummer}", coupletten, liedType, liedNummer);
            return null;
        }

        lied.Coupletten.AddRange(verwijzingen);
        return lied;
    }

    private static bool TryParseCoupletten(string input, out IReadOnlyCollection<CouplettenVerwijzing> verwijzingen)
    {
        var normalized = RangeSeparator().Replace(input.Trim(), "-");
        var result = new List<CouplettenVerwijzing>();

        foreach (var part in ListSeparator().Split(normalized))
        {
            var range = part.Trim().Split('-', StringSplitOptions.TrimEntries);
            if (range.Length is < 1 or > 2
                || !int.TryParse(range[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
                || first <= 0)
            {
                verwijzingen = [];
                return false;
            }

            int? last = null;
            if (range.Length == 2)
            {
                if (!int.TryParse(range[1], NumberStyles.None, CultureInfo.InvariantCulture, out var end)
                    || end < first)
                {
                    verwijzingen = [];
                    return false;
                }
                last = end;
            }

            result.Add(new CouplettenVerwijzing { CoupletVanaf = first, CoupletTotEnMet = last });
        }

        verwijzingen = result;
        return result.Count > 0;
    }

    [GeneratedRegex(@"\btot\s+en\s+met\b|\bt\s*/\s*m\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RangeSeparator();

    [GeneratedRegex(@",|/|&|\ben\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ListSeparator();
}
