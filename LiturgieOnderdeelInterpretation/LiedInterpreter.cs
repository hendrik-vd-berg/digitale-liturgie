using GKU.DigitaleLiturgie.Models;
using Microsoft.Extensions.Logging;

namespace GKU.DigitaleLiturgie.LiturgieOnderdeelInterpretation;

public class LiedInterpreter(ILogger<LiedInterpreter> logger, LiedbundelsRepository.LiedbundelsRepository liedbundelsRepository) : BaseInterprerter(logger)
{
    private readonly ILogger<LiedInterpreter> logger = logger;

    public Lied? Interpret(int liedType, int liedNummer, string? coupletten)
	{
		logger.LogInformation("Interpreteren van lied, liedType: {liedType}, nummer: {liedNummer}, coupletten: {coupletten}", liedType, liedNummer, coupletten);
		LiedType liedbundelType;
		if (!liedbundelsRepository.TryGetLiedType(liedType, out liedbundelType)) return null;
		Lied result = new() { Type = liedbundelType, Nummer = liedNummer };
		if (!string.IsNullOrWhiteSpace(coupletten))
		{
			IReadOnlyCollection<CouplettenVerwijzing> couplettenVerwijzingen = ParseCoupletten(coupletten);
			if (couplettenVerwijzingen.Count != 0) result.Coupletten.AddRange(couplettenVerwijzingen);
		}
		return result;
	}

	private IReadOnlyCollection<CouplettenVerwijzing> ParseCoupletten(string input)
	{
		logger.LogDebug("Interpreteren van coupletten {input}", input);
		input = input.Trim().Replace("tot en met", "-", StringComparison.OrdinalIgnoreCase).Replace("t/m", "-", StringComparison.OrdinalIgnoreCase).Replace('/', ',').Replace('&', ',').Replace("en", ",", StringComparison.OrdinalIgnoreCase);
		List<CouplettenVerwijzing> result = new();
		var categorizedElements = CatagorizeElements(input);
		int i = -1;
		CouplettenVerwijzing? verwijzing = null;
		while (++i < categorizedElements.Count)
		{
			var categorizedElement = categorizedElements[i];
			if (categorizedElement.elementType != ElementType.Number) continue;
			int value = int.Parse(input.Substring(categorizedElement.startPosition, (categorizedElement.endPosition - categorizedElement.startPosition) + 1));
			if (verwijzing is null)
			{
				verwijzing = new() { CoupletVanaf = value };
				continue;
			}
			ElementType previousElementType = categorizedElements[i - 1].elementType;
			switch (previousElementType)
			{
				case ElementType.Colon:
				case ElementType.Delimiter:
				case ElementType.Other:
					result.Add(verwijzing!);
					verwijzing = new() { CoupletVanaf = value };
					break;

				case ElementType.Hyphen:
					verwijzing!.CoupletTotEnMet = value;
					result.Add(verwijzing!);
					verwijzing = null;
					break;
			}
		}
		if (verwijzing is not null) result.Add(verwijzing!);
		return result.AsReadOnly();
	}
}