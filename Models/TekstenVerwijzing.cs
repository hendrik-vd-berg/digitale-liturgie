using System.Text;

namespace GKU.DigitaleLiturgie.Models;

public class TekstenVerwijzing
{
	public int HoofdstukVanaf { get; set; }
	public int? HoofdstukTotEnMet { get; set; }
	public int? VersVanaf { get; set; }
	public int? VersTotEnMet { get; set; }

	public virtual bool Equals(TekstenVerwijzing? other)
	{
		if (other is null) return false;
		if (object.ReferenceEquals(this, other!)) return true;
		return this.HoofdstukVanaf == other!.HoofdstukVanaf
			&& ((!this.HoofdstukTotEnMet.HasValue && !other!.HoofdstukTotEnMet.HasValue) || this.HoofdstukTotEnMet == other!.HoofdstukTotEnMet)
			&& ((!this.VersVanaf.HasValue && !other!.VersVanaf.HasValue) || this.VersVanaf == other!.VersVanaf)
			&& ((!this.VersTotEnMet.HasValue && !other!.VersTotEnMet.HasValue) || this.VersTotEnMet == other!.VersTotEnMet);
	}

	public override bool Equals(object? obj)
	{
		return Equals(obj as TekstenVerwijzing) || base.Equals(obj);
	}

	public override int GetHashCode()
	{
		int hash = 13;
		hash += 7 * HoofdstukVanaf.GetHashCode();
		hash += 7 * HoofdstukTotEnMet.GetHashCode();
		hash += 7 * VersVanaf.GetHashCode();
		hash += 7 * VersTotEnMet.GetHashCode();
		return hash;
	}

	public override string ToString()
	{
		StringBuilder sb = new();
		sb.Append(HoofdstukVanaf);
		if (VersVanaf.HasValue) sb.Append(":").Append(VersVanaf.Value);
		if ((HoofdstukTotEnMet.HasValue && HoofdstukTotEnMet.Value > HoofdstukVanaf) || VersTotEnMet.HasValue) sb.Append("-");
		if (HoofdstukTotEnMet.HasValue && HoofdstukTotEnMet.Value > HoofdstukVanaf) sb.Append(HoofdstukTotEnMet.Value);
		if (VersTotEnMet.HasValue && HoofdstukTotEnMet.HasValue && HoofdstukTotEnMet.Value > HoofdstukVanaf) sb.Append(":");
		if (VersTotEnMet.HasValue) sb.Append(VersTotEnMet.Value);
		return sb.ToString();
	}

	public static bool operator ==(TekstenVerwijzing lhs, TekstenVerwijzing rhs) => lhs?.Equals(rhs) ?? false;

	public static bool operator !=(TekstenVerwijzing lhs, TekstenVerwijzing rhs) => !lhs?.Equals(rhs) ?? true;
}