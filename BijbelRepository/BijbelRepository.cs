using GKU.DigitaleLiturgie.BijbelRepository.Serialization;
using GKU.DigitaleLiturgie.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace GKU.DigitaleLiturgie.BijbelRepository;

public class BijbelRepository(IMemoryCache cache)
{
    private static Lazy<Dictionary<string, string>> bijbelboekenResourceNames = new(() =>
    {
        var prefix = $"{typeof(BijbelRepository).Namespace}.Bijbel.";
        return typeof(BijbelRepository).Assembly.GetManifestResourceNames()
        .Where(mrn => mrn.StartsWith(prefix) && mrn.EndsWith(".json"))
        .ToDictionary(k => k.Substring(prefix.Length, k.Length - (5 + prefix.Length)).Replace(")", " "), v => v);
    });
    private static readonly Lazy<BijbelboekModelJsonSerializerContext> bijbelboekModelJsonSerializerContext = new(() => new BijbelboekModelJsonSerializerContext(new JsonSerializerOptions() { PropertyNameCaseInsensitive = true }));

    public string[] BijbelboekNamen =>
        bijbelboekenResourceNames.Value.Keys.ToArray();

    public async Task<BijbelboekModel> GetBijbelboekAsync(string bijbelboek)
    {
        if (cache.TryGetValue(bijbelboek, out BijbelboekModel? result)) return result!;
        var resName = bijbelboekenResourceNames.Value[bijbelboek];
        using var stream = typeof(BijbelRepository).Assembly.GetManifestResourceStream(resName)!;
        result = await JsonSerializer.DeserializeAsync<BijbelboekModel>(stream, bijbelboekModelJsonSerializerContext.Value.BijbelboekModel);
        cache.Set(bijbelboek, result!);
        return result!;
    }
}