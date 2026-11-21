using IBibleRepository = GKU.DigitaleLiturgie.BijbelRepository.IBijbelRepository;
using GKU.DigitaleLiturgie.Models;
using GKU.DigitaleLiturgie.WebApp.Models;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public sealed class BijbeltekstModelFactory(IBibleRepository bijbelRepository)
{
    public async Task<LiturgieOnderdeelModel> CreateAsync(Schriftlezing schriftlezing, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var bijbelboek = await bijbelRepository.GetBijbelboekAsync(schriftlezing.Bijbelboek, cancellationToken);
        var tekstregels = new List<string>();
        int? vorigHoofdstuk = null;

        foreach (var hoofdstuk in bijbelboek.Inhoud.OrderBy(hoofdstuk => hoofdstuk.Key))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!schriftlezing.Verwijzingen.Any(verwijzing => IsHoofdstukInRange(hoofdstuk.Key, verwijzing)))
            {
                continue;
            }

            foreach (var vers in hoofdstuk.Value.OrderBy(vers => vers.Key))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (schriftlezing.Verwijzingen.Any(verwijzing => IsVersInRange(hoofdstuk.Key, vers.Key, verwijzing)))
                {
                    var versLabel = vorigHoofdstuk == hoofdstuk.Key ? vers.Key.ToString() : $"{hoofdstuk.Key}:{vers.Key}";
                    tekstregels.Add($"{versLabel}. {vers.Value}");
                    vorigHoofdstuk = hoofdstuk.Key;
                }
            }
        }

        return new LiturgieOnderdeelModel
        {
            Koptekst = schriftlezing.ToString(),
            Tekstregels = [.. tekstregels]
        };
    }

    private static bool IsHoofdstukInRange(int hoofdstuk, TekstenVerwijzing verwijzing) =>
        hoofdstuk >= verwijzing.HoofdstukVanaf
        && hoofdstuk <= (verwijzing.HoofdstukTotEnMet ?? verwijzing.HoofdstukVanaf);

    private static bool IsVersInRange(int hoofdstuk, int vers, TekstenVerwijzing verwijzing)
    {
        var laatsteHoofdstuk = verwijzing.HoofdstukTotEnMet ?? verwijzing.HoofdstukVanaf;
        if (hoofdstuk < verwijzing.HoofdstukVanaf || hoofdstuk > laatsteHoofdstuk) return false;

        var eersteVers = verwijzing.VersVanaf ?? 1;
        var laatsteVers = verwijzing.VersTotEnMet
            ?? (laatsteHoofdstuk == verwijzing.HoofdstukVanaf ? verwijzing.VersVanaf ?? int.MaxValue : int.MaxValue);

        if (hoofdstuk == verwijzing.HoofdstukVanaf && vers < eersteVers) return false;
        if (hoofdstuk == laatsteHoofdstuk && vers > laatsteVers) return false;
        return true;
    }
}
