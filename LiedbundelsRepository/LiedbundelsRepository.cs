using GKU.DigitaleLiturgie.LiedbundelsRepository.Models;
using GKU.DigitaleLiturgie.LiedbundelsRepository.Serialization;
using GKU.DigitaleLiturgie.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace GKU.DigitaleLiturgie.LiedbundelsRepository;

public class LiedbundelsRepository(ILogger<LiedbundelsRepository> logger, IMemoryCache cache)
{
    private static readonly Dictionary<int, Liedbundel> liedBundels = new()
    {
        { 1, new(LiedType.Psalm, "Psalmen 1773") },
        { 2, new(LiedType.Gezang, "Liedbundel Gereformeerde Kerk Urk") },
        { 3, new(LiedType.Opwekking, "Opwekking") },
        { 4, new(LiedType.JohannesDeHeer, "Johannes de Heer") },
        { 99, new(LiedType.Overig, "Overig") }
    };
    private static Lazy<Dictionary<string, string>> liedbundelenResourceNames = new(() =>
    {
        var prefix = $"{typeof(LiedbundelsRepository).Namespace}.Liedbundels.";
        return typeof(LiedbundelsRepository).Assembly.GetManifestResourceNames()
        .Where(mrn => mrn.StartsWith(prefix) && mrn.EndsWith(".json"))
        .ToDictionary(k => k.Substring(prefix.Length, k.Length - (5 + prefix.Length)).Replace(")", " "), v => v);
    });
    private static readonly Lazy<LiedbundelsModelJsonSerializerContext> liedbundelsModelJsonSerializerContext = new(() => new LiedbundelsModelJsonSerializerContext(new JsonSerializerOptions() { PropertyNameCaseInsensitive = true }));

    public bool TryGetLiedType(int input, out LiedType liedType)
    {
        logger.LogInformation("Poging om liedtype {input} te bepalen", input);
        if (liedBundels.TryGetValue(input, out Liedbundel? liedbundel))
        {
            logger.LogDebug("Liedtype {input} bepaald, liedbunel: {liedbundel}", input, liedbundel!);
            liedType = liedbundel!.LiedType;
            return true;
        }
        logger.LogWarning("Liedtype {input} kon niet worden bepaald", input);
        liedType = LiedType.Onbekend;
        return false;
    }

    public async Task<LiedbundelModel?> GetLiedbundelAsync(int liedType)
    {
        if (!liedBundels.ContainsKey(liedType))
        {
            logger.LogWarning("Geen overeenkomstige liedbundel voor {liedType} gevonden", liedType);
            return null;
        }
        string bundelNaam = liedBundels[liedType].Naam;
        if (cache.TryGetValue(bundelNaam, out LiedbundelModel? result)) return result!;
        var resName = liedbundelenResourceNames.Value[bundelNaam];
        using var stream = typeof(LiedbundelsRepository).Assembly.GetManifestResourceStream(resName);
        result = await JsonSerializer.DeserializeAsync<LiedbundelModel>(stream, liedbundelsModelJsonSerializerContext.Value.LiedbundelModel);
        cache.Set(bundelNaam, result!);
        return result!;
    }
}