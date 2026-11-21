using System.Text;

namespace GKU.DigitaleLiturgie.Models;

public class Schriftlezing : IEquatable<Schriftlezing>
{
    public required string Bijbelboek { get; init; }
    public List<TekstenVerwijzing> Verwijzingen { get; } = [];

    public bool Equals(Schriftlezing? other) =>
        other is not null
        && Bijbelboek == other.Bijbelboek
        && Verwijzingen.SequenceEqual(other.Verwijzingen);

    public override bool Equals(object? obj) => obj is Schriftlezing other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Bijbelboek);
        foreach (var verwijzing in Verwijzingen)
        {
            hash.Add(verwijzing);
        }
        return hash.ToHashCode();
    }

    public override string ToString()
    {
        var result = new StringBuilder(Bijbelboek);
        if (Verwijzingen.Count > 0)
        {
            result.Append(' ').Append(Verwijzingen[0]);
            foreach (var verwijzing in Verwijzingen.Skip(1))
            {
                result.Append(", ").Append(verwijzing);
            }
        }
        return result.ToString();
    }

    public static bool operator ==(Schriftlezing? lhs, Schriftlezing? rhs) =>
        ReferenceEquals(lhs, rhs) || lhs?.Equals(rhs) == true;

    public static bool operator !=(Schriftlezing? lhs, Schriftlezing? rhs) => !(lhs == rhs);
}
