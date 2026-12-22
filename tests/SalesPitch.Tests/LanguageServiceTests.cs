using SalesPitch.Commands;
using SalesPitch.Services.Language;
using Xunit;

namespace SalesPitch.Tests;

public class LanguageServiceTests
{
    public static TheoryData<ILanguageService, string> Languages => new()
    {
        { new EnglishLanguageService(), "Once upon a time… Every day… One day… Because of that… Because of that… Until finally…" },
        { new FrenchLanguageService(), "Il était une fois… Chaque jour… Un jour… Grâce à cela… Grâce à cela… Jusqu'au jour où…" },
        { new GermanLanguageService(), "Es war einmal… Jeden Tag… Eines Tages… Deshalb… Deshalb… Bis schließlich…" },
        { new SpanishLanguageService(), "Érase una vez… Todos los días… Un día… A causa de eso… A causa de eso… Hasta que por fin…" }
    };

    [Theory]
    [MemberData(nameof(Languages), DisableDiscoveryEnumeration = true)]
    public void Every_framework_is_described_in_the_menu_and_the_prompt(ILanguageService language, string steps)
    {
        foreach (SalesPitchFramework framework in Enum.GetValues<SalesPitchFramework>())
        {
            string label = language.SalesPitchFrameworkMarkup(framework);

            Assert.StartsWith(framework.ToString(), label);
            Assert.Contains(label, Prompt(language, framework));
        }

        Assert.Contains(steps, Prompt(language, SalesPitchFramework.Pixar));
    }

    private static string Prompt(ILanguageService language, SalesPitchFramework framework)
        => language.GetChatGPTUserPrompt(new SalesPitchSettings { Framework = framework });
}
