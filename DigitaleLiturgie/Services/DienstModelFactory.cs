using GKU.DigitaleLiturgie.WebApp.Models;
using GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;
using GKU.DigitaleLiturgie.Models;
using GKU.PortaalApi.Dto;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public class DienstModelFactory(ILogger<DienstModelFactory> logger, LiturgieOnderdeelModelFactory liturgieOnderdeelModelFactory, LiedInterpreter liedInterpreter, SchriftlezingInterpreter schriftlezingInterpreter)
{
    public async Task<DienstModel> CreateAsync(ServiceDto serviceDto, bool includeDetails = true)
	{
        DienstModel result = new()
		{
            Id = serviceDto.Id,
			Collecte = serviceDto.Day?.Offertory,
			DagOmschrijving = serviceDto.Day?.Description,
			KerkNaam = serviceDto.Church?.Name,
			OrganistNaam = serviceDto.Organist?.FullName,
			PredikantNaam = serviceDto.Preacher?.FullName,
			PredikantOmschrijving = serviceDto.Preacher?.Description,
			Schriftlezing = serviceDto.ScriptureReading?.Trim(),
			Tekst = serviceDto.ScriptureText?.Trim(),
			Thema = serviceDto.Theme,
			Tijdstip = serviceDto.DateTime
		};
		if (includeDetails && !string.IsNullOrWhiteSpace(result.Schriftlezing))
		{
			await foreach (var lezing in GetLezingenAsync(result.Schriftlezing!))
			{
				result.Lezingen.Add(lezing);
            }
		}
		if (includeDetails && !string.IsNullOrWhiteSpace(result.Tekst))
		{
			await foreach (var tekst in GetLezingenAsync(result.Tekst!))
			{
				result.Lezingen.Add(tekst);
			}
		}
		if (includeDetails && serviceDto.Songs?.Count != 0)
		{
			foreach (var song in serviceDto.Songs ?? [])
			{
				var onderdeel = await GetLiedAsync(song.SongType, song.SongNumber, song.Verses);
				if (onderdeel is not null) result.Liederen.Add(onderdeel);
			}
		}
		return result;
	}

	private async IAsyncEnumerable<LiturgieOnderdeelModel> GetLezingenAsync(string schriftlezing)
	{
		logger.LogInformation("ophalen van schriftlezing {schriftlezing}", schriftlezing);
		IEnumerable<Schriftlezing> schriftlezingen = schriftlezingInterpreter.Interpret(schriftlezing);
        foreach (Schriftlezing item in schriftlezingen)
		{
			LiturgieOnderdeelModel? liturgieOnderdeel = default;
            try
			{
				liturgieOnderdeel = await liturgieOnderdeelModelFactory.CreateAsync(item);
			}
			catch (Exception e)
			{
				logger.LogWarning(e, "Fout tijdens ophalen van gedeelte van schriftlezing {item}", item);
			}
            if (liturgieOnderdeel is not null)
				{
				yield return liturgieOnderdeel!;
			}
        }		
	}

	private async Task<LiturgieOnderdeelModel?> GetLiedAsync(int liedType, int liedNummer, string? coupletten)
	{
		logger.LogInformation("ophalen van lied, liedType: {liedType}, nummer: {liedNummer}, coupletten: {coupletten}", liedType, liedNummer, coupletten);
		LiturgieOnderdeelModel? result = default;
		Lied? lied = liedInterpreter.Interpret(liedType, liedNummer, coupletten);
		if (lied is not null)
		{
			try
			{
				result = await liturgieOnderdeelModelFactory.CreateAsync(lied!);
			}
			catch (Exception e)
			{
				logger.LogWarning(e, "Fout tijdens ophalen van lied {lied}", lied);
			}
		}
		return result;
	}
}