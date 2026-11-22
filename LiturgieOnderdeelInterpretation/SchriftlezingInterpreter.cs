using System.Globalization;
using System.Text.RegularExpressions;
using GKU.DigitaleLiturgie.BijbelRepository;
using GKU.DigitaleLiturgie.Models;
using Microsoft.Extensions.Logging;

namespace GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;

public sealed partial class SchriftlezingInterpreter(ILogger<SchriftlezingInterpreter> logger, IBijbelRepository bijbelRepository)
{
    private enum ElementType { Number, Colon, Hyphen, Delimiter, Other }

    private readonly IReadOnlyList<string> _bijbelboekNamen = bijbelRepository.BijbelboekNamen;


    public IEnumerable<Schriftlezing> Interpret(string input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(input);
        logger.LogDebug("Interpreteren van schriftlezing {Input}", input);
        List<Schriftlezing> result = new();
        input = ConjunctionRegex().Replace(input.Trim(), ",");
        var boekNamenPositions = FindBoeknamen(input).ToArray();
        for (int i = boekNamenPositions.Length - 1; i >= 0; i--)
        {
            var item = boekNamenPositions[i];
            var categorizedElements = CategorizeElements(input, item.endPosition);
            Schriftlezing schriftlezing = CreateTekstgedeelte(input, item.boeknaam, categorizedElements);
            if (schriftlezing.Verwijzingen.Count != 0)
            {
                result.Insert(0, schriftlezing);
            }

            input = input.Remove(item.startPosition);
        }
        return result;
    }

    private static List<(ElementType elementType, int startPosition, int endPosition)> CategorizeElements(string input, int startingFrom = 0)
    {
        var result = new List<(ElementType elementType, int startPosition, int endPosition)>();
        if ((uint)startingFrom >= (uint)input.Length) return result;

        var currentType = ElementType.Other;
        var currentStart = startingFrom;
        var currentEnd = startingFrom;
        for (var index = startingFrom; index < input.Length; index++)
        {
            var characterType = GetElementType(input[index]);
            if (currentType != characterType && currentType != ElementType.Number && characterType != ElementType.Number)
            {
                if (currentType == ElementType.Other) currentType = characterType;
                else characterType = currentType;
            }

            if (characterType == currentType)
            {
                currentEnd = index;
            }
            else
            {
                result.Add((currentType, currentStart, currentEnd));
                currentType = characterType;
                currentStart = currentEnd = index;
            }
        }

        if (currentType == ElementType.Number) result.Add((currentType, currentStart, currentEnd));
        return result;
    }

    private static ElementType GetElementType(char character) => character switch
    {
        ':' => ElementType.Colon,
        '-' => ElementType.Hyphen,
        ',' or '/' => ElementType.Delimiter,
        _ when char.IsDigit(character) => ElementType.Number,
        _ => ElementType.Other
    };

    private IEnumerable<(string boeknaam, int startPosition, int endPosition)> FindBoeknamen(string input)
    {
        int pos = -1;
        while (pos < input.Length - 4)
        {
            pos++;
            char c = input[pos];
            if (char.IsWhiteSpace(c) || c == '.' || c == ',' || c == '/') pos++;
            int oldPos = pos;
            if (TryGetBijbelboekAt(input, ref pos, out string? boeknaam))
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
            if (!int.TryParse(input.AsSpan(categorizedElement.startPosition, categorizedElement.endPosition - categorizedElement.startPosition + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value <= 0)
            {
                throw new FormatException("De schriftlezing bevat een ongeldig hoofdstuk- of versnummer.");
            }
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

    [GeneratedRegex(@"\ben\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ConjunctionRegex();

    private bool TryGetBijbelboekAt(string input, ref int pos, out string? boeknaam)
    {
        string part = input[pos..];
        int lengthCorrection = 0;
        if (part.StartsWith("1. ", StringComparison.Ordinal) || part.StartsWith("2. ", StringComparison.Ordinal) || part.StartsWith("3. ", StringComparison.Ordinal))
        {
            part = part.Remove(1, 1);
            lengthCorrection = -1;
        }

        if (part.StartsWith("1 Cor", StringComparison.OrdinalIgnoreCase) || part.StartsWith("2 Cor", StringComparison.OrdinalIgnoreCase))
        {
            var englishBookName = part.StartsWith("1 Corinthians", StringComparison.OrdinalIgnoreCase)
                ? "1 Corinthians"
                : part.StartsWith("2 Corinthians", StringComparison.OrdinalIgnoreCase)
                    ? "2 Corinthians"
                    : part[..5];
            var canonicalBookName = $"{part[0]} Korintiërs";
            part = string.Concat(canonicalBookName, part.AsSpan(englishBookName.Length));
            lengthCorrection = canonicalBookName.Length - englishBookName.Length;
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
            boeknaam = _bijbelboekNamen.FirstOrDefault(bijbelboekToCompare => bijbelboekToCompare.StartsWith(part, StringComparison.OrdinalIgnoreCase));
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
