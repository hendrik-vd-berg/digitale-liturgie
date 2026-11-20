using GKU.DigitaleLiturgie.BijbelRepository;
using GKU.DigitaleLiturgie.Models;
using Microsoft.Extensions.Logging;

namespace GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;

public class SchriftlezingInterpreter(ILogger<SchriftlezingInterpreter> logger, BijbelRepository.BijbelRepository bijbelRepository) : BaseInterprerter(logger)
{
    private readonly ILogger<SchriftlezingInterpreter> logger = logger;

    public IEnumerable<Schriftlezing> Interpret(string input)
	{
		logger.LogInformation("Interpeting scripture reading {input}", input);
		ArgumentNullException.ThrowIfNullOrEmpty(input);
		List<Schriftlezing> result = new();
		input = input.Trim();
		var boekNamenPositions = FindBoeknamen(input).ToArray();
		for (int i = boekNamenPositions.Length - 1; i >= 0; i--)
		{
			var item = boekNamenPositions[i];
			var categorizedElements = CatagorizeElements(input, item.endPosition);
			Schriftlezing schriftlezing = CreateTekstgedeelte(input, item.boeknaam, categorizedElements);
			if (schriftlezing.Verwijzingen.Count != 0)
			{
				result.Insert(0, schriftlezing);
			}

			input = input.Remove(item.startPosition);
		}
		return result;
	}

	private IEnumerable<(string boeknaam, int startPosition, int endPosition)> FindBoeknamen(string input)
	{
		int pos = -1;
		while (pos < input.Length - 4)
		{
			pos++;
			char c = input[pos];
			if (char.IsWhiteSpace(c) || c == '.' || c == ',' || c == '/') pos++;
			int oldPos = pos;
			if (TrygetBijbelboekAt(input, ref pos, out string? boeknaam))
			{
				yield return (boeknaam!, oldPos, pos);
			}
		}
	}

	private Schriftlezing CreateTekstgedeelte(string input, string boeknaam, List<(ElementType elementType, int startPosition, int endPosition)> categorizedElements)
	{
		Schriftlezing result = new() { Bijbelboek = boeknaam };
		int i = -1;
		TekstenVerwijzing? verwijzing = null;
		while (++i < categorizedElements.Count)
		{
			var categorizedElement = categorizedElements[i];
			if (categorizedElement.elementType != ElementType.Number) continue;
			int value = int.Parse(input.Substring(categorizedElement.startPosition, (categorizedElement.endPosition - categorizedElement.startPosition) + 1));
			if (verwijzing is null)
			{
				verwijzing = new() { HoofdstukVanaf = value };
				continue;
			}
			ElementType previousElementType = categorizedElements[i - 1].elementType;
			switch (previousElementType)
			{
				case ElementType.Colon:
					CreateTekstgedeelteAfterColon(verwijzing, value);
					break;

				case ElementType.Delimiter:
				case ElementType.Other:
					result.Verwijzingen.Add(verwijzing);
					verwijzing = CreateTekstgedeelteAfterDelimiter(verwijzing, value, i < categorizedElements.Count - 1 ? categorizedElements[i + 1].elementType : null);
					break;

				case ElementType.Hyphen:
					CreateTekstgedeelteAfterHyphen(verwijzing, value, i < categorizedElements.Count - 1 ? categorizedElements[i + 1].elementType : null);
					break;
			}
		}
		if (verwijzing is not null) result.Verwijzingen.Add(verwijzing);
		return result;
	}

	private void CreateTekstgedeelteAfterColon(TekstenVerwijzing verwijzing, int value)
	{
		if (verwijzing.VersVanaf.HasValue) verwijzing.VersTotEnMet = value;
		else verwijzing.VersVanaf = value;
	}

	private TekstenVerwijzing? CreateTekstgedeelteAfterDelimiter(TekstenVerwijzing verwijzing, int value, ElementType? nextElementType)
	{
		if (!nextElementType.HasValue)
		{
			if (verwijzing.HoofdstukTotEnMet.HasValue)
			{
				return new() { HoofdstukVanaf = verwijzing.HoofdstukTotEnMet.Value, VersVanaf = value };
			}
			if (verwijzing.VersVanaf.HasValue)
			{
				return new() { HoofdstukVanaf = verwijzing.HoofdstukVanaf, VersVanaf = value };
			}
			return new() { HoofdstukVanaf = value };
		}
		switch (nextElementType.Value)
		{
			case ElementType.Colon:
				return new() { HoofdstukVanaf = value };

			case ElementType.Delimiter:
			case ElementType.Other:
				if (verwijzing.HoofdstukTotEnMet.HasValue)
				{
					return new() { HoofdstukVanaf = verwijzing.HoofdstukTotEnMet.Value, VersVanaf = value };
				}
				return new() { HoofdstukVanaf = verwijzing.HoofdstukVanaf, VersVanaf = value };

			case ElementType.Hyphen:
				if (verwijzing.HoofdstukTotEnMet.HasValue)
				{
					return new() { HoofdstukVanaf = verwijzing.HoofdstukTotEnMet.Value, VersVanaf = value };
				}
				return new() { HoofdstukVanaf = verwijzing.HoofdstukVanaf, VersVanaf = value };
		}
		return null;
	}

	private void CreateTekstgedeelteAfterHyphen(TekstenVerwijzing verwijzing, int value, ElementType? nextElementType)
	{
		if (verwijzing.HoofdstukTotEnMet.HasValue)
		{
			verwijzing.VersTotEnMet = value;
			return;
		}
		if (nextElementType.HasValue && nextElementType.Value == ElementType.Colon)
		{
			verwijzing.HoofdstukTotEnMet = value;
			return;
		}
		verwijzing.VersTotEnMet = value;
	}

	private bool TrygetBijbelboekAt(string input, ref int pos, out string? boeknaam)
	{
		string part = input[pos..];
		int lengthCorrection = 0;
		if (part.StartsWith("1. ") || part.StartsWith("2. ") || part.StartsWith("3. "))
		{
			part = part.Remove(1, 1);
			lengthCorrection = 1;
        }
		
		if (part.StartsWith("1 Cor", StringComparison.InvariantCultureIgnoreCase) || part.StartsWith("2 Cor", StringComparison.InvariantCultureIgnoreCase))
		{
			part = $"{part.Remove(2)}K{part[4..]}";
		}
		else if (part.StartsWith("Richteren", StringComparison.InvariantCultureIgnoreCase))
		{
			part = string.Concat("Rechters", part.AsSpan(10));
			lengthCorrection = -2;
		}
		else if (part.StartsWith("Rich", StringComparison.InvariantCultureIgnoreCase))
		{
			part = $"Rech{part[4..]}";
		}
		else if (part.StartsWith("Col", StringComparison.InvariantCultureIgnoreCase))
		{
			part = string.Concat("K", part.AsSpan(1));
		}
		else if (part.StartsWith("Luk", StringComparison.InvariantCultureIgnoreCase))
		{
			part = string.Concat(part.Remove(2), "c", part.AsSpan(4));
		}
		else if (part.StartsWith("Mark", StringComparison.InvariantCultureIgnoreCase))
		{
			part = string.Concat(part.Remove(3), "c", part.AsSpan(5));
		}
        else if (part.StartsWith("HC zondag", StringComparison.InvariantCultureIgnoreCase))
        {
            part = string.Concat("Heidelbergse Catechismus", part.AsSpan(9));
			lengthCorrection = 15;
        }
        else if (part.StartsWith("Catechismus zondag", StringComparison.InvariantCultureIgnoreCase))
        {
            part = string.Concat("Heidelbergse Catechismus", part.AsSpan(18));
			lengthCorrection = 6;
        }
        else if (part.StartsWith("zondag", StringComparison.InvariantCultureIgnoreCase))
		{
			part = string.Concat("Heidelbergse Catechismus", part.AsSpan(6));
			lengthCorrection = 18;
        }
        else if (part.StartsWith("HC", StringComparison.InvariantCultureIgnoreCase))
        {
            part = string.Concat("Heidelbergse Catechismus", part.AsSpan(2));
			lengthCorrection = 22;
        }
        else if (part.StartsWith("Catechismus", StringComparison.InvariantCultureIgnoreCase))
        {
            part = string.Concat("Heidelbergse Catechismus", part.AsSpan(11));
			lengthCorrection = 13;
        }
        else if (part.StartsWith("Cat.", StringComparison.InvariantCultureIgnoreCase))
        {
            part = string.Concat("Heidelbergse Catechismus", part.AsSpan(4));
            lengthCorrection = 20;
        }
        else if (part.StartsWith("Cat", StringComparison.InvariantCultureIgnoreCase))
        {
            part = string.Concat("Heidelbergse Catechismus", part.AsSpan(3));
            lengthCorrection = 21;
        }

        int length = part.Length;
		do
		{
			part = part.Remove(length).TrimEnd();
			length = part.Length;
			boeknaam = bijbelRepository.BijbelboekNamen.FirstOrDefault(bijbelboekToCompare => bijbelboekToCompare.StartsWith(part, StringComparison.OrdinalIgnoreCase));
			if (!string.IsNullOrWhiteSpace(boeknaam))
			{
				pos += length - lengthCorrection;
				return true;
			}
			length--;
		}
		while (length > 2);
		boeknaam = null;
		return false;
	}
}