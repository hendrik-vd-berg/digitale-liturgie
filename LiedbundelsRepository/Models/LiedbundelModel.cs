namespace GKU.DigitaleLiturgie.LiedbundelsRepository.Models;

public class LiedbundelModel
{
    public sealed class LiederenDictionary : Dictionary<int, LiedModel>
    { }

    public sealed class LiedModel
    {
        public sealed class CouplettenDictionary : Dictionary<string, string>
        { }

        public required string Titel { get; set; }
        public string? Subtitel { get; set; }
        public required CouplettenDictionary Verzen { get; set; }
    }

    public required string Liedbundel { get; set; }
    public required LiederenDictionary Liederen { get; set; }
}
