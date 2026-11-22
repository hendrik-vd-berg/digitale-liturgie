using System.Text.Json;
using GKU.DigitaleLiturgie.BijbelRepository.Serialization;
using GKU.DigitaleLiturgie.BijbelRepository.Models;
using Microsoft.Extensions.Caching.Memory;

namespace GKU.DigitaleLiturgie.BijbelRepository;

public sealed class BijbelRepository(IMemoryCache cache) : IBijbelRepository
{
    private static readonly Lazy<Dictionary<string, string>> ResourceNames = new(() =>
    {
        var prefix = $"{typeof(BijbelRepository).Namespace}.Bijbel.";
        return typeof(BijbelRepository).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal))
            .ToDictionary(
                name => name[prefix.Length..^5].Replace(")", " ", StringComparison.Ordinal),
                name => name,
                StringComparer.OrdinalIgnoreCase);
    });

    private static readonly Lazy<IReadOnlyList<string>> BookNames = new(() => Array.AsReadOnly(ResourceNames.Value.Keys.ToArray()));
    private static readonly BijbelboekModelJsonSerializerContext JsonContext =
        new(new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

    public IReadOnlyList<string> BijbelboekNamen => BookNames.Value;

    public async Task<BijbelboekModel> GetBijbelboekAsync(string bijbelboek, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(bijbelboek);

        if (cache.TryGetValue<BijbelboekModel>(bijbelboek, out var cached) && cached is not null)
        {
            return cached;
        }

        if (!ResourceNames.Value.TryGetValue(bijbelboek, out var resourceName))
        {
            throw new KeyNotFoundException($"Bijbelboek '{bijbelboek}' is niet beschikbaar.");
        }

        await using var stream = typeof(BijbelRepository).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Ingesloten Bijbelbestand '{resourceName}' ontbreekt.");
        var result = await JsonSerializer.DeserializeAsync(stream, JsonContext.BijbelboekModel, cancellationToken)
            ?? throw new JsonException($"Bijbelbestand '{resourceName}' bevat geen gegevens.");
        cache.Set(bijbelboek, result);
        return result;
    }
}
