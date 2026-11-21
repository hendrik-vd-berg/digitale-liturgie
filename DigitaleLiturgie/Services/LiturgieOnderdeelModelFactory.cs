using GKU.DigitaleLiturgie.WebApp.Models;
using BibleRepository = GKU.DigitaleLiturgie.BijbelRepository.BijbelRepository;
using HymnRepository = GKU.DigitaleLiturgie.LiedbundelsRepository.LiedbundelsRepository;
using GKU.DigitaleLiturgie.Models;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public class LiturgieOnderdeelModelFactory(ILogger<LiturgieOnderdeelModelFactory> logger, BibleRepository bijbelRepository, HymnRepository liedbundelsRepository)
{
    public async Task<LiturgieOnderdeelModel> CreateAsync(Schriftlezing schriftlezing)
	{
		logger.LogInformation("Aanmaken van liturgie-onderdeel {schriftlezing}", schriftlezing);
		var bijbelboek = await bijbelRepository.GetBijbelboekAsync(schriftlezing.Bijbelboek);
		List<string> teksten = new();
		List<TekstenVerwijzing> verwijzingen = schriftlezing.Verwijzingen.ToList();
		foreach (var hoofdstuk in bijbelboek.Inhoud.OrderBy(kv => kv.Key))
		{
			foreach (TekstenVerwijzing verwijzing in verwijzingen)
			{
				if (IsHoofdstukInRange(hoofdstuk.Key, verwijzing.HoofdstukVanaf, verwijzing.HoofdstukTotEnMet))
				{
					string s = hoofdstuk.Key + ":";
					foreach (var tekst in hoofdstuk.Value.OrderBy(kv => kv.Key))
					{
						if (IsTekstInRange(hoofdstuk.Key, tekst.Key, verwijzing.HoofdstukVanaf, verwijzing.VersVanaf, verwijzing.HoofdstukTotEnMet, verwijzing.VersTotEnMet))
						{
							s += $"{tekst.Key}. {tekst.Value}";
							teksten.Add(s);
							s = String.Empty;
						}
					}
				}
			}
		}
		return new()
		{
			Koptekst = schriftlezing.ToString(),
			Tekstregels = teksten.ToArray()
		};
	}

	public async Task<LiturgieOnderdeelModel> CreateAsync(Lied lied)
	{
		logger.LogInformation("Aanmaken van liturgie-onderdeel {lied}", lied);
		LiedbundelModel? liedbundel = await liedbundelsRepository.GetLiedbundelAsync((int)lied.Type);
		if (liedbundel is null)
		{
			logger.LogWarning("De opgegeven liedbundel {bundelnaam} kon niet worden gevonde.", lied.Type);
			return new LiturgieOnderdeelModel()
			{
				Koptekst = lied.ToString(),
				Tekstregels = new[] { "De opgegeven liedbundel kon niet worden gevonden." }
			};
		}
		else if (!liedbundel!.Liederen.ContainsKey(lied.Nummer))
		{
			logger.LogWarning("Het opgegeven lied {lied} kon niet worden gevonden in de bundel {bundelnaam}", lied, liedbundel!.Liedbundel);
			return new LiturgieOnderdeelModel()
			{
				Koptekst = lied.ToString(),
				Tekstregels = new[] { "Het opgegeven lied bestaat niet in de opgegeven bundel of kon niet worden gevonden." }
			};
		}
		return new LiturgieOnderdeelModel()
		{
			Koptekst = lied.ToString(),
			Tekstregels = ExtractCoupletten(liedbundel!.Liederen[lied.Nummer], lied.Coupletten)
		};
	}

	private string[] ExtractCoupletten(LiedbundelModel.LiedModel liedModel, IEnumerable<CouplettenVerwijzing> coupletten)
	{
		logger.LogDebug("Extracting coupletten");
		if (coupletten is null || !coupletten.Any()) coupletten = new[] { new CouplettenVerwijzing() { CoupletVanaf = 1, CoupletTotEnMet = int.MaxValue } };
		List<string> result = [];
		foreach (var couplet in liedModel.Verzen)
		{
			if (!string.IsNullOrWhiteSpace(couplet.Value) && IsCoupletInVerwijzingen(couplet.Key, coupletten))
			{
				string contents = $"{couplet.Key} {couplet.Value.Trim()}".Trim();
				result.Add(contents);
			}
		}
		return result.ToArray();
	}

	private bool IsCoupletInVerwijzingen(string coupletNummer, IEnumerable<CouplettenVerwijzing> coupletten)
	{
		logger.LogDebug("Controleren of couplet {coupletNummer} moet worden meegenomen", coupletNummer);
		int parsedCoupletNummer;
		if (!int.TryParse(coupletNummer, out parsedCoupletNummer))
		{
			logger.LogDebug("Couplet {coupletNummer} betreft geen getal en wordt daarom meegenomen", coupletNummer);
			return true;
		}
		foreach (var verwijzing in coupletten)
		{
			if (parsedCoupletNummer >= verwijzing.CoupletVanaf && parsedCoupletNummer <= (verwijzing.CoupletTotEnMet.HasValue ? verwijzing.CoupletTotEnMet.Value : verwijzing.CoupletVanaf))
			{
				logger.LogDebug("Couplet {coupletNummer} is genoemd en wordt daarom meegenomen", coupletNummer);
				return true;
			}
		}
		return false;
	}

	private bool IsHoofdstukInRange(int hoofdstuk, int hoofdstukVanaf, int? hoofdstukTotEnMet)
	{
		if (!hoofdstukTotEnMet.HasValue) return hoofdstuk == hoofdstukVanaf;
		else return hoofdstuk >= hoofdstukVanaf && hoofdstuk <= hoofdstukTotEnMet.Value;
	}

	private bool IsTekstInRange(int hoofdstuk, int vers, int hoofdstukVanaf, int? versVanaf, int? hoofdstukTotEnMet, int? versTotEnMet)
	{
		if (!hoofdstukTotEnMet.HasValue)
		{
			if (!versVanaf.HasValue) return hoofdstuk == hoofdstukVanaf;
			else if (!versTotEnMet.HasValue) return hoofdstuk == hoofdstukVanaf && vers == versVanaf.Value;
			else return hoofdstuk == hoofdstukVanaf && vers >= versVanaf.Value && vers <= versTotEnMet.Value;
		}
		if (!versVanaf.HasValue) versVanaf = 1;
		if (!versTotEnMet.HasValue) versTotEnMet = int.MaxValue;
		if (hoofdstuk == hoofdstukVanaf)
		{
			if (hoofdstukTotEnMet.Value == hoofdstukVanaf) return vers >= versVanaf.Value && vers <= versTotEnMet.Value;
			else return vers >= versVanaf.Value;
		}
		else if (hoofdstuk == hoofdstukTotEnMet.Value) return vers <= versTotEnMet.Value;
		else return hoofdstuk > hoofdstukVanaf && hoofdstuk < hoofdstukTotEnMet.Value;
	}
}