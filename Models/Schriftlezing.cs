using System.Text;

namespace GKU.DigitaleLiturgie.Models;

public class Schriftlezing
{
	public string Bijbelboek { get; init; } = default!;
	public List<TekstenVerwijzing> Verwijzingen { get; } = new List<TekstenVerwijzing>();

	public bool Equals(Schriftlezing? other)
	{
		if (other is null) return false;
		if (object.ReferenceEquals(this, other!)) return true;
		return this.Bijbelboek == other!.Bijbelboek
			&& Verwijzingen.SequenceEqual(other!.Verwijzingen);
	}

	public override bool Equals(object? obj)
	{
		return Equals(obj as Schriftlezing) || base.Equals(obj);
	}

	public override int GetHashCode()
	{
		int hash = 13;
		hash += 7 * Bijbelboek.GetHashCode();
		foreach (TekstenVerwijzing verwijzing in Verwijzingen)
		{
			hash += 7 * verwijzing.GetHashCode();
		}

		return hash;
	}

	public override string ToString()
	{
		StringBuilder sb = new(Bijbelboek);
		if (Verwijzingen.Count > 0)
		{
			sb.Append(" ").Append(Verwijzingen[0]);
			foreach (TekstenVerwijzing verwijzing in Verwijzingen.Skip(1))
			{
				sb.Append(", ").Append(verwijzing);
			}
		}
		return sb.ToString();
	}

	public static bool operator ==(Schriftlezing lhs, Schriftlezing rhs) => lhs?.Equals(rhs) ?? false;

	public static bool operator !=(Schriftlezing lhs, Schriftlezing rhs) => !lhs?.Equals(rhs) ?? true;
}