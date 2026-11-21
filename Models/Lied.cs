namespace GKU.DigitaleLiturgie.Models;

public class Lied : IEquatable<Lied>
{
    public required LiedType Type { get; init; }
    public required int Nummer { get; init; }
    public List<CouplettenVerwijzing> Coupletten { get; } = [];

    public bool Equals(Lied? other) =>
        other is not null
        && Type == other.Type
        && Nummer == other.Nummer
        && Coupletten.SequenceEqual(other.Coupletten);

    public override bool Equals(object? obj) => obj is Lied other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Type);
        hash.Add(Nummer);
        foreach (var couplet in Coupletten)
        {
            hash.Add(couplet);
        }
        return hash.ToHashCode();
    }

    public override string ToString() => Coupletten.Count == 0
        ? $"{Type} {Nummer}"
        : $"{Type} {Nummer}:{string.Join(", ", Coupletten)}";

    public static bool operator ==(Lied? lhs, Lied? rhs) => ReferenceEquals(lhs, rhs) || lhs?.Equals(rhs) == true;
    public static bool operator !=(Lied? lhs, Lied? rhs) => !(lhs == rhs);
}
