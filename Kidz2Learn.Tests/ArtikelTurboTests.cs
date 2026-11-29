using Kidz2Learn.Model;
using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Tasks;
using Xunit;

namespace Kidz2Learn.Tests;

public class ArtikelTurboTests
{
    private static ArtikelWort Wort(string text) => ArtikelTurbo.Woerter.Single(w => w.Text == text);

    [Theory]
    [InlineData("hund", Wortart.Nomen, "der")]
    [InlineData("nase", Wortart.Nomen, "die")]
    [InlineData("haus", Wortart.Nomen, "das")]
    [InlineData("rasen", Wortart.Verb, null)]
    [InlineData("turnen", Wortart.Verb, null)]
    [InlineData("blau", Wortart.Adjektiv, null)]
    [InlineData("unter", Wortart.WoWort, null)]
    [InlineData("oben", Wortart.WoWort, null)]
    public void WordsCarryTheirClassAndArticle(string text, Wortart art, string? artikel)
    {
        Assert.Equal(new ArtikelWort(text, art, artikel), Wort(text));
    }

    [Theory]
    [InlineData("arm")]
    [InlineData("fest")]
    [InlineData("die")]
    [InlineData("leiter")]
    [InlineData("milch")]
    [InlineData("blumen")]
    [InlineData("ner")]
    [InlineData("tor")]
    public void AmbiguousWordsAndSyllablesStayOut(string text)
    {
        Assert.DoesNotContain(ArtikelTurbo.Woerter, w => w.Text == text);
    }

    [Fact]
    public void EveryArticleTagSitsOnANoun()
    {
        Assert.All(WordMeta.Data.Values.Where(w => w.Tags.Any(t => t.StartsWith("artikel-"))),
            w => Assert.Contains("noun", w.Tags));
    }

    [Fact]
    public void ARoundMixesArticlesAndOtherClassesWithoutRepeats()
    {
        var rng = new Random(1);
        var gezogen = new List<ArtikelWort>();
        for (var runde = 0; runde < 200; runde++)
        {
            var gezeigt = new HashSet<string>();
            var woerter = Enumerable.Range(0, 12).Select(_ => ArtikelTurbo.Naechstes(rng, gezeigt)).ToList();
            Assert.Equal(12, woerter.Select(w => w.Text).Distinct().Count());
            gezogen.AddRange(woerter);
        }

        double Anteil(Func<ArtikelWort, bool> f) => (double)gezogen.Count(f) / gezogen.Count;
        Assert.InRange(Anteil(w => w.Art == Wortart.Nomen), 0.65, 0.75);
        foreach (var artikel in ArtikelTurbo.Artikel)
            Assert.InRange(Anteil(w => w.Artikel == artikel), 0.19, 0.28);
        Assert.InRange(Anteil(w => w.Art == Wortart.Verb), 0.07, 0.13);
    }

    [Fact]
    public void ANounNeedsBothArticles()
    {
        var hund = Wort("hund");
        Assert.True(ArtikelTurbo.Richtig(hund, new ArtikelAntwort("der", "die")));
        Assert.False(ArtikelTurbo.Richtig(hund, new ArtikelAntwort("das", "die")));
        Assert.False(ArtikelTurbo.Richtig(hund, new ArtikelAntwort("der", "der")));
        Assert.False(ArtikelTurbo.Richtig(hund, new ArtikelAntwort(KeinNomen: true)));
    }

    [Fact]
    public void ANonNounTakesAnyKeinNomenAndOnlyTheRightClassEarnsTheBonus()
    {
        var blau = Wort("blau");
        var richtigeArt = new ArtikelAntwort(KeinNomen: true, Wortart: Wortart.Adjektiv);
        var falscheArt = new ArtikelAntwort(KeinNomen: true, Wortart: Wortart.Verb);

        Assert.True(ArtikelTurbo.Richtig(blau, new ArtikelAntwort(KeinNomen: true)));
        Assert.True(ArtikelTurbo.Richtig(blau, falscheArt));
        Assert.False(ArtikelTurbo.Richtig(blau, new ArtikelAntwort("das", "die")));
        Assert.Equal((2, 1), ArtikelTurbo.Punkte(blau, richtigeArt, 0));
        Assert.Equal((2, 0), ArtikelTurbo.Punkte(blau, falscheArt, 0));
        Assert.Equal((1, 1), ArtikelTurbo.Punkte(blau, richtigeArt, 3));
    }

    [Theory]
    [InlineData(5, 5, 0, true)]
    [InlineData(4, 4, 0, false)]
    [InlineData(6, 8, 0, true)]
    [InlineData(5, 8, 0, false)]
    [InlineData(6, 6, 3, false)]
    public void ARoundCountsWithEnoughWordsMostlyAtTheFirstAttempt(int ersterVersuch, int geschafft,
        int uebersprungen, bool erwartet)
    {
        Assert.Equal(erwartet, ArtikelTurbo.Geschafft(ersterVersuch, geschafft, uebersprungen));
    }

    [Fact]
    public void AnItemKeepsWhatWasAskedAndChosen()
    {
        var falsch = ArtikelTurbo.Item(Wort("hund"), new ArtikelAntwort("das", "die"), 1200);
        Assert.Equal(("hund", "falsch", "der/die", "das/die"),
            (falsch.Text, falsch.Ergebnis, falsch.Soll, falsch.Antwort));

        var uebersprungen = ArtikelTurbo.Item(Wort("blau"), null, 5000);
        Assert.Equal(("uebersprungen", "Adjektiv", null),
            (uebersprungen.Ergebnis, uebersprungen.Soll, uebersprungen.Antwort));
    }

    [Fact]
    public async Task TheMixerLaunchesTheRoundAsALongTask()
    {
        var definition = Assert.Single(EventTaskRegistry.All, d => d.Skills.Contains(Skill.ReadArticle));
        Assert.True(definition.FesteDauer);
        var generator = new AdaptiveTaskGenerator(new FakeSkillMasteryStore(), new Random(1));
        var chosen = await generator.ChooseAnyAsync([Skill.ReadArticle]);
        Assert.Equal("artikel-turbo", chosen.View);
    }
}
