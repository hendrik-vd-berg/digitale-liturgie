using System.Text;

namespace GKU.DigitaleLiturgie.Models;

public class Lied
{
	public required LiedType Type { get; init; }
	public required int Nummer { get; init; }
	public List<CouplettenVerwijzing> Coupletten { get; } = [];

	public bool Equals(Lied? other)
	{
		if (other is null) return false;
		if (object.ReferenceEquals(this, other!)) return true;
		return this.Type.Equals(other!.Type)
			&& this.Nummer == other!.Nummer
			&& this.Coupletten.SequenceEqual(other!.Coupletten);
	}

	public override bool Equals(object? obj)
	{
		return Equals(obj as Lied) || base.Equals(obj);
	}

	public override int GetHashCode()
	{
		int hash = Type.GetHashCode();
		hash ^= Nummer.GetHashCode();
		hash ^= Coupletten.GetHashCode();
		return hash;
	}

	public override string ToString()
	{
		StringBuilder result = new StringBuilder($"{Type} {Nummer}");
		if (Coupletten.Count != 0)
		{
			string coupletten = Coupletten.Select(v => v.ToString()).Aggregate((current, next) => current + ", " + next);
			result.Append($":{coupletten}");
		}
		return result.ToString();
	}

	public static bool operator ==(Lied lhs, Lied rhs) => lhs?.Equals(rhs) ?? false;

	public static bool operator !=(Lied lhs, Lied rhs) => !lhs?.Equals(rhs) ?? true;
}