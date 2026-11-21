using System.Text;

namespace GKU.DigitaleLiturgie.Models;

public class TekstenVerwijzing : IEquatable<TekstenVerwijzing>
{
    public int HoofdstukVanaf { get; set; }
    public int? HoofdstukTotEnMet { get; set; }
    public int? VersVanaf { get; set; }
    public int? VersTotEnMet { get; set; }

    public virtual bool Equals(TekstenVerwijzing? other) =>
        other is not null
        && HoofdstukVanaf == other.HoofdstukVanaf
        && HoofdstukTotEnMet == other.HoofdstukTotEnMet
        && VersVanaf == other.VersVanaf
        && VersTotEnMet == other.VersTotEnMet;

    public override bool Equals(object? obj) => obj is TekstenVerwijzing other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(HoofdstukVanaf, HoofdstukTotEnMet, VersVanaf, VersTotEnMet);

    public override string ToString()
    {
        var result = new StringBuilder().Append(HoofdstukVanaf);
        if (VersVanaf is { } versVanaf) result.Append(':').Append(versVanaf);
        if (HoofdstukTotEnMet is { } hoofdstukTotEnMet && hoofdstukTotEnMet > HoofdstukVanaf)
        {
            result.Append('-').Append(hoofdstukTotEnMet);
            if (VersTotEnMet is { } versTotEnMet) result.Append(':').Append(versTotEnMet);
        }
        else if (VersTotEnMet is { } versTotEnMet)
        {
            result.Append('-').Append(versTotEnMet);
        }
        return result.ToString();
    }

    public static bool operator ==(TekstenVerwijzing? lhs, TekstenVerwijzing? rhs) =>
        ReferenceEquals(lhs, rhs) || lhs?.Equals(rhs) == true;

    public static bool operator !=(TekstenVerwijzing? lhs, TekstenVerwijzing? rhs) => !(lhs == rhs);
}
