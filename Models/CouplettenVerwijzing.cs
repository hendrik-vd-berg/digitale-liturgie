namespace GKU.DigitaleLiturgie.Models;

public class CouplettenVerwijzing : IEquatable<CouplettenVerwijzing>
{
    public required int CoupletVanaf { get; set; }
    public int? CoupletTotEnMet { get; set; }

    public virtual bool Equals(CouplettenVerwijzing? other) =>
        other is not null
        && CoupletVanaf == other.CoupletVanaf
        && CoupletTotEnMet == other.CoupletTotEnMet;

    public override bool Equals(object? obj) => obj is CouplettenVerwijzing other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(CoupletVanaf, CoupletTotEnMet);

    public override string ToString() => CoupletTotEnMet is { } end
        ? $"{CoupletVanaf}-{end}"
        : CoupletVanaf.ToString();

    public static bool operator ==(CouplettenVerwijzing? lhs, CouplettenVerwijzing? rhs) =>
        ReferenceEquals(lhs, rhs) || lhs?.Equals(rhs) == true;

    public static bool operator !=(CouplettenVerwijzing? lhs, CouplettenVerwijzing? rhs) => !(lhs == rhs);
}
