using GKU.DigitaleLiturgie.LiedbundelsRepository.Models;
using GKU.DigitaleLiturgie.Models;

namespace GKU.DigitaleLiturgie.LiedbundelsRepository;

public interface ILiedbundelsRepository
{
    Task<LiedbundelModel?> GetLiedbundelAsync(LiedType liedType, CancellationToken cancellationToken = default);
}
