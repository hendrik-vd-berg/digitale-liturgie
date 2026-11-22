using GKU.DigitaleLiturgie.Models;
using GKU.DigitaleLiturgie.WebApp.Models;
using IHymnRepository = GKU.DigitaleLiturgie.LiedbundelsRepository.ILiedbundelsRepository;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public sealed class LiedtekstModelFactory(IHymnRepository liedbundelsRepository)
{
    public async Task<LiturgieOnderdeelModel> CreateAsync(Lied lied, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var bundel = await liedbundelsRepository.GetLiedbundelAsync(lied.Type, cancellationToken);
        if (bundel is null)
        {
            return Missing(lied, "De opgegeven liedbundel kon niet worden gevonden.");
        }

        if (!bundel.Liederen.TryGetValue(lied.Nummer, out var liedModel))
        {
            return Missing(lied, "Het opgegeven lied bestaat niet in de opgegeven bundel of kon niet worden gevonden.");
        }

        List<CouplettenVerwijzing> coupletten = lied.Coupletten.Count == 0
            ? [new CouplettenVerwijzing { CoupletVanaf = 1, CoupletTotEnMet = int.MaxValue }]
            : lied.Coupletten;
        var tekstregels = liedModel.Verzen
            .Where(vers => !string.IsNullOrWhiteSpace(vers.Value) && IsGeselecteerdCouplet(vers.Key, coupletten))
            .Select(vers => $"{vers.Key} {vers.Value.Trim()}")
            .ToArray();

        return new LiturgieOnderdeelModel
        {
            Koptekst = lied.ToString(),
            Tekstregels = tekstregels
        };
    }

    private static bool IsGeselecteerdCouplet(string nummer, IEnumerable<CouplettenVerwijzing> selecties)
    {
        if (!int.TryParse(nummer, out var nummeriekCouplet)) return true;
        return selecties.Any(selectie =>
            nummeriekCouplet >= selectie.CoupletVanaf
            && nummeriekCouplet <= (selectie.CoupletTotEnMet ?? selectie.CoupletVanaf));
    }

    private static LiturgieOnderdeelModel Missing(Lied lied, string melding) => new()
    {
        Koptekst = lied.ToString(),
        Tekstregels = [melding]
    };
}
