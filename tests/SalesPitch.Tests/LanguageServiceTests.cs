using SalesPitch.Commands;
using SalesPitch.Services.Language;
using Xunit;

namespace SalesPitch.Tests;

public class LanguageServiceTests
{
    public static TheoryData<ILanguageService, string, string> Languages => new()
    {
        { new EnglishLanguageService(), "Once upon a time", "Until finally" },
        { new FrenchLanguageService(), "Il était une fois", "Jusqu'au jour où" },
        { new GermanLanguageService(), "Es war einmal", "Bis schließlich" },
        { new SpanishLanguageService(), "Érase una vez", "Hasta que por fin" }
    };

    [Theory]
    [MemberData(nameof(Languages), DisableDiscoveryEnumeration = true)]
    public void Every_framework_is_described_in_the_menu_and_the_prompt(ILanguageService language, string first, string last)
    {
        foreach (SalesPitchFramework framework in Enum.GetValues<SalesPitchFramework>())
        {
            string label = language.SalesPitchFrameworkMarkup(framework);

            Assert.StartsWith(framework.ToString(), label);
            Assert.Contains(label, Prompt(language, framework));
        }

        string pixar = Prompt(language, SalesPitchFramework.Pixar);
        Assert.Contains(first, pixar);
        Assert.Contains(last, pixar);
    }

    private static string Prompt(ILanguageService language, SalesPitchFramework framework)
        => language.GetChatGPTUserPrompt(new SalesPitchSettings { Framework = framework });
}
