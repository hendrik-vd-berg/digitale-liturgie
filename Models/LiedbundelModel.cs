namespace GKU.DigitaleLiturgie.Models;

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

	public string Liedbundel { get; set; } = default!;
	public LiederenDictionary Liederen { get; set; } = default!;
}