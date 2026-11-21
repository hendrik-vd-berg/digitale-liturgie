using GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;
using GKU.DigitaleLiturgie.Models;
using GKU.DigitaleLiturgie.WebApp.Models;
using GKU.PortaalApi.Dto;

namespace GKU.DigitaleLiturgie.WebApp.Services;

public sealed class DienstModelFactory(
    ILogger<DienstModelFactory> logger,
    SchriftlezingInterpreter schriftlezingInterpreter,
    LiedInterpreter liedInterpreter,
    BijbeltekstModelFactory bijbeltekstModelFactory,
    LiedtekstModelFactory liedtekstModelFactory)
{
    public DienstModel CreateSummary(ServiceDto serviceDto)
    {
        ArgumentNullException.ThrowIfNull(serviceDto);

        return new DienstModel
        {
            Id = serviceDto.Id,
            DayId = serviceDto.DayId,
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
    }

    public async Task<DienstModel> CreateAsync(ServiceDto serviceDto, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceDto);
        cancellationToken.ThrowIfCancellationRequested();
        var result = CreateSummary(serviceDto);

        await AddSchriftlezingenAsync(result.Schriftlezing, result.Lezingen, cancellationToken);
        await AddSchriftlezingenAsync(result.Tekst, result.Teksten, cancellationToken);

        if (serviceDto.Songs is not null)
        {
            foreach (var songDto in serviceDto.Songs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (songDto is null)
                {
                    logger.LogWarning("Het GKU-portaal retourneerde een lege liedverwijzing voor dienst {ServiceId}", serviceDto.Id);
                    continue;
                }

                result.Liederen.Add(await CreateLiedAsync(songDto, cancellationToken));
            }
        }

        return result;
    }

    private async Task AddSchriftlezingenAsync(
        string? verwijzing,
        ICollection<LiturgieOnderdeelModel> bestemming,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(verwijzing)) return;

        Schriftlezing[] schriftlezingen;
        try
        {
            schriftlezingen = schriftlezingInterpreter.Interpret(verwijzing).ToArray();
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException)
        {
            logger.LogWarning(exception, "Schriftlezing {Verwijzing} kon niet worden geïnterpreteerd", verwijzing);
            bestemming.Add(MissingSchrifttekst(verwijzing));
            return;
        }

        if (schriftlezingen.Length == 0)
        {
            logger.LogWarning("Geen Bijbelboek gevonden in schriftlezing {Verwijzing}", verwijzing);
            bestemming.Add(MissingSchrifttekst(verwijzing));
            return;
        }

        foreach (var schriftlezing in schriftlezingen)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var model = await bijbeltekstModelFactory.CreateAsync(schriftlezing, cancellationToken);
                bestemming.Add(model.Tekstregels.Length == 0
                    ? MissingSchrifttekst(model.Koptekst)
                    : model);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException or IOException or System.Text.Json.JsonException or NotSupportedException)
            {
                logger.LogWarning(exception, "Bijbeltekst voor {Verwijzing} kon niet worden opgehaald", schriftlezing);
                bestemming.Add(MissingSchrifttekst(schriftlezing.ToString()));
            }
        }
    }

    private async Task<LiturgieOnderdeelModel> CreateLiedAsync(SongDto songDto, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Lied? lied;
        try
        {
            lied = liedInterpreter.Interpret(songDto.SongType, songDto.SongNumber, songDto.Verses);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException)
        {
            logger.LogWarning(exception, "Liedtype {LiedType}, nummer {LiedNumber} kon niet worden geïnterpreteerd", songDto.SongType, songDto.SongNumber);
            return MissingLiedtekst($"Lied {songDto.SongType} {songDto.SongNumber}");
        }

        if (lied is null)
        {
            logger.LogWarning("Liedtype {LiedType}, nummer {LiedNumber} is niet herkend", songDto.SongType, songDto.SongNumber);
            return MissingLiedtekst($"Lied {songDto.SongType} {songDto.SongNumber}");
        }

        try
        {
            var model = await liedtekstModelFactory.CreateAsync(lied, cancellationToken);
            return model.Tekstregels.Length == 0
                ? MissingLiedtekst(model.Koptekst)
                : model;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException or IOException or System.Text.Json.JsonException or NotSupportedException)
        {
            logger.LogWarning(exception, "Liedtekst voor {Lied} kon niet worden opgehaald", lied);
            return MissingLiedtekst(lied.ToString());
        }
    }

    private static LiturgieOnderdeelModel MissingSchrifttekst(string verwijzing) => new()
    {
        Koptekst = verwijzing,
        Tekstregels = ["De volledige Bijbeltekst kon niet worden weergegeven. De opgegeven verwijzing blijft hierboven staan."]
    };

    private static LiturgieOnderdeelModel MissingLiedtekst(string verwijzing) => new()
    {
        Koptekst = verwijzing,
        Tekstregels = ["De liedtekst kon niet worden weergegeven."]
    };
}
