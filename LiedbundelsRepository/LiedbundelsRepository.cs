using System.Text.Json;
using GKU.DigitaleLiturgie.LiedbundelsRepository.Models;
using GKU.DigitaleLiturgie.LiedbundelsRepository.Serialization;
using GKU.DigitaleLiturgie.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace GKU.DigitaleLiturgie.LiedbundelsRepository;

public sealed class LiedbundelsRepository(ILogger<LiedbundelsRepository> logger, IMemoryCache cache) : ILiedbundelsRepository
{
    private static readonly IReadOnlyDictionary<LiedType, Liedbundel> Liedbundels = new Dictionary<LiedType, Liedbundel>
    {
        [LiedType.Psalm] = new(LiedType.Psalm, "Psalmen 1773"),
        [LiedType.Gezang] = new(LiedType.Gezang, "Liedbundel Gereformeerde Kerk Urk"),
        [LiedType.Opwekking] = new(LiedType.Opwekking, "Opwekking"),
        [LiedType.JohannesDeHeer] = new(LiedType.JohannesDeHeer, "Johannes de Heer"),
        [LiedType.Overig] = new(LiedType.Overig, "Overig")
    };

    private static readonly Lazy<Dictionary<string, string>> ResourceNames = new(() =>
    {
        var prefix = $"{typeof(LiedbundelsRepository).Namespace}.Liedbundels.";
        return typeof(LiedbundelsRepository).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal))
            .ToDictionary(
                name => name[prefix.Length..^5].Replace(")", " ", StringComparison.Ordinal),
                name => name,
                StringComparer.OrdinalIgnoreCase);
    });

    private static readonly LiedbundelsModelJsonSerializerContext JsonContext =
        new(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

    public async Task<LiedbundelModel?> GetLiedbundelAsync(LiedType liedType, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!Liedbundels.TryGetValue(liedType, out var liedbundel))
        {
            logger.LogWarning("Geen liedbundel gevonden voor liedtype {LiedType}", liedType);
            return null;
        }

        var bundelNaam = liedbundel.Naam;
        if (cache.TryGetValue<LiedbundelModel>(bundelNaam, out var cached) && cached is not null)
        {
            return cached;
        }

        if (!ResourceNames.Value.TryGetValue(bundelNaam, out var resourceName))
        {
            throw new InvalidOperationException($"Ingesloten liedbundelbestand voor '{bundelNaam}' ontbreekt.");
        }

        await using var stream = typeof(LiedbundelsRepository).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Ingesloten liedbundelbestand '{resourceName}' ontbreekt.");
        var result = await JsonSerializer.DeserializeAsync(stream, JsonContext.LiedbundelModel, cancellationToken)
            ?? throw new JsonException($"Liedbundelbestand '{resourceName}' bevat geen gegevens.");
        cache.Set(bundelNaam, result);
        return result;
    }
}
