using GKU.DigitaleLiturgie.Models;

namespace GKU.DigitaleLiturgie.BijbelRepository;

public interface IBijbelRepository
{
    IReadOnlyList<string> BijbelboekNamen { get; }
    Task<BijbelboekModel> GetBijbelboekAsync(string bijbelboek, CancellationToken cancellationToken = default);
}
