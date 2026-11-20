namespace GKU.DigitaleLiturgie.Models;

public class CouplettenVerwijzing
{
	public required int CoupletVanaf { get; set; }
	public int? CoupletTotEnMet { get; set; }

	public virtual bool Equals(CouplettenVerwijzing? other)
	{
		if (other is null) return false;
		if (object.ReferenceEquals(this, other!)) return true;
		return this.CoupletVanaf == other!.CoupletVanaf
			&& (!this.CoupletTotEnMet.HasValue && !other!.CoupletTotEnMet.HasValue) || this.CoupletTotEnMet == other!.CoupletTotEnMet;
	}

	public override bool Equals(object? obj)
	{
		return Equals(obj as CouplettenVerwijzing) || base.Equals(obj);
	}

	public override int GetHashCode()
	{
		int hash = 13;
		hash += 7 * CoupletVanaf.GetHashCode();
		hash += 7 * CoupletTotEnMet.GetHashCode();
		return hash;
	}

	public override string ToString()
	{
		string result = CoupletVanaf.ToString();
		if (CoupletTotEnMet.HasValue)
		{
			result += $"-{CoupletTotEnMet.Value}";
		}
		return result;
	}

	public static bool operator ==(CouplettenVerwijzing lhs, CouplettenVerwijzing rhs) => lhs?.Equals(rhs) ?? false;

	public static bool operator !=(CouplettenVerwijzing lhs, CouplettenVerwijzing rhs) => !lhs?.Equals(rhs) ?? true;
}