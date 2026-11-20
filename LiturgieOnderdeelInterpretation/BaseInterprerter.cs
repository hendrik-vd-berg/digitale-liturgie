using Microsoft.Extensions.Logging;

namespace GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;

public abstract class BaseInterprerter(ILogger<BaseInterprerter> logger)
{
    private readonly ILogger<BaseInterprerter> logger = logger;

    protected enum ElementType
	{
		Number,
		Colon,
		Hyphen,
		Delimiter,
		Other
	}

	protected List<(ElementType elementType, int startPosition, int endPosition)> CatagorizeElements(string input, int startingFrom = 0)
	{
		logger.LogDebug("Categoriseren van de elementen binnen de invoer {input} met start positie {startingFrom}", input, startingFrom);
		List<(ElementType elementType, int startPosition, int endPosition)> result = [];
		ElementType currentElementType = ElementType.Other;
		int currentStartPosition = startingFrom; ;
		int currentEndPosition = startingFrom; ;
		for (int i = startingFrom; i < input.Length; i++)
		{
			ElementType charElementType = ElementType.Other;
			char c = input[i];
			if (char.IsDigit(c)) charElementType = ElementType.Number;
			else if (c == ':') charElementType = ElementType.Colon;
			else if (c == '-') charElementType = ElementType.Hyphen;
			else if (c == ':') charElementType = ElementType.Colon;
			else if (c == '/' || c == ',') charElementType = ElementType.Delimiter;
			if (currentElementType != charElementType && currentElementType != ElementType.Number && charElementType != ElementType.Number)
			{
				if (currentElementType == ElementType.Other) currentElementType = charElementType;
				else charElementType = currentElementType;
			}
			if (charElementType == currentElementType) currentEndPosition = i;
			else
			{
				result.Add((elementType: currentElementType, startPosition: currentStartPosition, endPosition: currentEndPosition));
				currentElementType = charElementType;
				currentStartPosition = currentEndPosition = i;
			}
		}
		if (currentElementType == ElementType.Number) result.Add((elementType: currentElementType, startPosition: currentStartPosition, endPosition: currentEndPosition));
		return result;
	}
}