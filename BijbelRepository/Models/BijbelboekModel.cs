namespace GKU.DigitaleLiturgie.BijbelRepository.Models;

public class BijbelboekModel
{
    public sealed class Hoofdstukken : Dictionary<int, Verzen>
    { }

    public sealed class Verzen : Dictionary<int, string>
    { }

    public required string Bijbelboek { get; set; }
    public string? Vertaling { get; set; }
    public required Hoofdstukken Inhoud { get; set; }
}
