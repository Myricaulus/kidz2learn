using Kidz2Learn.Model.Lesen;
using Xunit;

namespace Kidz2Learn.Tests;

public class VokallaengeTests
{
    private static VokalWort Wort(string wort) => Vokallaenge.Alle.Single(w => w.Wort == wort);

    private static List<VokalAufgabe> Viele(int stufe, float mastery = 0.5f, int anzahl = 2000)
    {
        var rng = new Random(4711 + stufe);
        return Enumerable.Range(0, anzahl).Select(_ => Vokallaenge.Generate(stufe, mastery, rng)).ToList();
    }

    private static Schreibweise Form(VokalAufgabe aufgabe, string option) =>
        Vokallaenge.Schreibweisen(Wort(aufgabe.Richtig), aufgabe.MitRaetsel).Single(s => s.Text == option);

    private static IEnumerable<Schreibweise> Falsche(VokalAufgabe aufgabe) =>
        aufgabe.Optionen.Where(o => o != aufgabe.Richtig).Select(o => Form(aufgabe, o));

    [Fact]
    public void EveryWord_IsUnique_AndHasThreeCluesThatNeverGiveItAway()
    {
        Assert.Equal(Vokallaenge.Alle.Count, Vokallaenge.Alle.Select(w => w.Wort).Distinct().Count());
        foreach (var wort in Vokallaenge.Alle)
        {
            Assert.Equal(3, wort.Hinweise.Length);
            var echte = Vokallaenge.Schreibweisen(wort, mitRaetsel: true).Where(s => s.Echt).Select(s => s.Text);
            foreach (var hinweis in wort.Hinweise)
            {
                Assert.Matches("[.!?]$", hinweis);
                foreach (var verraten in echte.Prepend(wort.Wort))
                    Assert.DoesNotContain(verraten.ToLowerInvariant(), hinweis.ToLowerInvariant());
            }
        }
    }

    [Theory]
    [InlineData("Biene", VokalArt.Ie)]
    [InlineData("Bühne", VokalArt.DehnungsH)]
    [InlineData("Boot", VokalArt.Doppelvokal)]
    [InlineData("Igel", VokalArt.Ohne)]
    [InlineData("Bär", VokalArt.Umlaut)]
    [InlineData("Mähne", VokalArt.Umlaut)]
    [InlineData("Brille", VokalArt.Doppelkonsonant)]
    [InlineData("Katze", VokalArt.CkTz)]
    [InlineData("Zucker", VokalArt.CkTz)]
    [InlineData("Fahrrad", VokalArt.DehnungsH)]
    public void Art_FollowsFromTheFirstVowelSpot(string wort, VokalArt art)
    {
        Assert.Equal(art, Wort(wort).Art);
    }

    [Fact]
    public void Muster_SplitsIntoTextVowelAndConsonantSpots()
    {
        var teile = Wort("Fahrrad").Teile;
        Assert.Equal(["F", "ah", "rr", "a", "d"], teile.Select(t => t.Text));
        Assert.Equal([true, false, true, false, true], teile.Select(t => t.Konsonant));
        Assert.Equal([false, true, false, true, false], teile.Select(t => t.Vokal));
        Assert.Equal("Vogel", Wort("Vogel").Wort);
    }

    [Fact]
    public void EveryArt_HasWords()
    {
        foreach (var art in Enum.GetValues<VokalArt>())
            Assert.True(Vokallaenge.Alle.Count(w => w.Art == art) >= 5, art.ToString());
    }

    [Theory]
    [InlineData("Biene", "Bine,Bihne,Biene,Biehne,Binne")]
    [InlineData("Bühne", "Büne,Bühne,Büene,Bünne")]
    [InlineData("Bär", "Bär,Bähr,Bäer,Ber,Bärr")]
    [InlineData("Igel", "Igel,Ihgel,Iegel,Iehgel,Iggel")]
    [InlineData("Zucker", "Zuker,Zuhker,Zueker,Zucker,Zukker")]
    [InlineData("Katze", "Kaze,Kahze,Kaaze,Kaahze,Katze,Kazze")]
    [InlineData("Kuh", "Ku,Kuh,Kue")]
    [InlineData("Hase", "Hase,Hahse,Haase,Haahse", "Hasse")]
    [InlineData("Bett", "Bet,Beht,Bett,Beeht", "Beet")]
    [InlineData("Brille", "Brile,Brihle,Briele,Brille,Briehle")]
    [InlineData("Zug", "Zug,Zuhg,Zueg,Zuk,Zuhk,Zuek")]
    [InlineData("Vogel", "Vogel,Vohgel,Voogel,Voohgel,Voggel,Fogel,Fohgel,Foogel,Foohgel,Foggel,Wogel,Wohgel,Woogel,Woohgel,Woggel")]
    public void Schreibweisen_CombineEverySpot_RealWordsOnlyWithTheRiddle(string wort, string ohneRaetsel,
        string nurMitRaetsel = "")
    {
        var ohne = ohneRaetsel.Split(',').Where(f => !Vokallaenge.NieAnbieten.Contains(f)).ToList();
        var mit = ohne.Concat(nurMitRaetsel.Split(',', StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal(ohne.Order(), Vokallaenge.Schreibweisen(Wort(wort)).Select(s => s.Text).Order());
        Assert.Equal(mit.Order(), Vokallaenge.Schreibweisen(Wort(wort), mitRaetsel: true).Select(s => s.Text).Order());
    }

    [Fact]
    public void Fahrrad_HasEveryMisspellingFromTheSchoolBook()
    {
        var formen = Vokallaenge.Schreibweisen(Wort("Fahrrad")).Select(s => s.Text).ToList();
        foreach (var f in new[]
                 {
                     "Farat", "Farad", "Farrat", "Farrad", "Fahrrat", "Fahrat", "Fahrad", "Faarat", "Faarad",
                     "Faarrat", "Faarrad", "Farraad", "Faahrraat", "Varrat", "Vahrrad"
                 })
            Assert.Contains(f, formen);
    }

    [Fact]
    public void Schreibweisen_ContainTheWordOnce_NoForbiddenWord_RealWordsOnlyWithTheRiddle()
    {
        foreach (var wort in Vokallaenge.Alle)
        {
            var formen = Vokallaenge.Schreibweisen(wort).ToList();
            Assert.Single(formen, f => f.Text == wort.Wort);
            Assert.Empty(formen.Single(f => f.Text == wort.Wort).Fehler);
            Assert.Equal(formen.Count, formen.DistinctBy(f => f.Text).Count());
            Assert.DoesNotContain(formen, f => f.Text != wort.Wort && f.Echt);
            Assert.DoesNotContain(Vokallaenge.Schreibweisen(wort, mitRaetsel: true),
                f => f.Text != wort.Wort && Vokallaenge.NieAnbieten.Contains(f.Text));
        }
    }

    [Theory]
    [InlineData("Biene", "Binne", "laenge")]
    [InlineData("Biene", "Bihne", "zeichen")]
    [InlineData("Bär", "Ber", "umlaut")]
    [InlineData("Bär", "Bärr", "laenge")]
    [InlineData("Ball", "Bahl", "laenge")]
    [InlineData("Katze", "Kazze", "zeichen")]
    [InlineData("Bett", "Beet", "echt")]
    [InlineData("Hase", "Hasse", "echt")]
    [InlineData("Zug", "Zuk", "auslaut")]
    [InlineData("Vogel", "Wogel", "fvw")]
    [InlineData("Fahrrad", "Farad", "zeichen+doppelt")]
    [InlineData("Fahrrad", "Varrat", "fvw+zeichen+auslaut")]
    [InlineData("Fahrrad", "Faahrraat", "zeichen+auslaut")]
    public void Fehlerart_NamesEveryWrongSpotInOrder(string wort, string option, string art)
    {
        Assert.Equal(art, Vokallaenge.Fehlerart(Wort(wort), option));
    }

    [Fact]
    public void WordsWithFewSpellings_AreMovedDown_NotLeftOut()
    {
        foreach (var mitRaetsel in new[] { false, true })
        {
            Assert.Contains(Wort("Kuh"), Vokallaenge.Woerter(1, mitRaetsel));
            Assert.DoesNotContain(Wort("Kuh"), Vokallaenge.Woerter(3, mitRaetsel));
        }
        Assert.Contains(Wort("Fahrrad"), Vokallaenge.Woerter(3, mitRaetsel: false));
    }

    [Fact]
    public void EveryWord_IsPlayedOnSomeLevel_AndEveryLevelHasWords()
    {
        foreach (var mitRaetsel in new[] { false, true })
        {
            var gespielt = Enumerable.Range(1, Vokallaenge.Stufen).SelectMany(s => Vokallaenge.Woerter(s, mitRaetsel))
                .Select(w => w.Wort).ToHashSet();
            Assert.All(Vokallaenge.Alle, w => Assert.Contains(w.Wort, gespielt));
            for (var stufe = 1; stufe <= Vokallaenge.Stufen; stufe++)
                Assert.True(Vokallaenge.Woerter(stufe, mitRaetsel).Count() >= 30, $"level {stufe}");
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Generate_OptionsAreDistinct_ContainTheWord_AndCarryTheirFehlerart(int stufe)
    {
        foreach (var aufgabe in Viele(stufe))
        {
            Assert.Contains(aufgabe.Richtig, aufgabe.Optionen);
            Assert.Equal(aufgabe.Optionen.Count, aufgabe.Optionen.Distinct().Count());
            Assert.Single(aufgabe.Fehlerarten, f => f.Value == "keine");
            Assert.Equal(aufgabe.Optionen.Order(), aufgabe.Fehlerarten.Keys.Order());
            // A word that can't fill the level's options without mastery isn't on that level.
            Assert.True(aufgabe.Optionen.Count >= Vokallaenge.Anzahl(stufe, 0), aufgabe.Richtig);
        }
    }

    [Theory]
    [InlineData(1, 0f, 3)]
    [InlineData(2, 0f, 4)]
    [InlineData(3, 0f, 5)]
    [InlineData(1, 1f, 6)]
    [InlineData(2, 1f, 7)]
    [InlineData(3, 1f, 8)]
    public void MoreMastery_MoreOptions_UpToWhatTheWordHas(int stufe, float mastery, int anzahl)
    {
        Assert.Equal(anzahl, Vokallaenge.Anzahl(stufe, mastery));
        var aufgaben = Viele(stufe, mastery);
        Assert.All(aufgaben, a => Assert.InRange(a.Optionen.Count, Vokallaenge.Anzahl(stufe, 0), anzahl));
        Assert.Contains(aufgaben, a => a.Optionen.Count == anzahl);
    }

    [Fact]
    public void Level1_OneSpotOffPerOption_OneHearableWhereTheWordHasOne_NoCkTz()
    {
        foreach (var aufgabe in Viele(1, mastery: 1))
        {
            Assert.NotEqual(VokalArt.CkTz, aufgabe.Art);
            var falsche = Falsche(aufgabe).ToList();
            Assert.All(falsche, f => Assert.Single(f.Fehler));
            var hoerbar = falsche.Count(f => f.Hoerbar);
            var hatHoerbare = Vokallaenge.Schreibweisen(Wort(aufgabe.Richtig), aufgabe.MitRaetsel)
                .Any(f => f.Hoerbar && f.Fehler.Count == 1);
            Assert.Equal(hatHoerbare, hoerbar >= 1);
            // Only one hearable while there are enough of the same length to fill up with.
            if (hatHoerbare && Wort(aufgabe.Richtig).Lang && falsche.Count(f => !f.Hoerbar) >= aufgabe.Optionen.Count - 2)
                Assert.Equal(1, hoerbar);
        }
    }

    [Fact]
    public void Level2_NothingHearable_AtMostTwoSpotsOff_UmlautWordsOfferAnE()
    {
        foreach (var aufgabe in Viele(2, mastery: 1))
        {
            Assert.All(Falsche(aufgabe), f =>
            {
                Assert.False(f.Hoerbar, f.Text);
                Assert.InRange(f.Fehler.Count, 1, 2);
            });
            if (aufgabe.Art == VokalArt.Umlaut)
                Assert.Contains(aufgabe.Fehlerarten.Values, f => f.Contains("umlaut"));
        }
    }

    [Fact]
    public void Level3_HalfOneSpotOff_CkTzWithTheDoubledLetter_AndSomeCombinations()
    {
        var aufgaben = Viele(3, mastery: 1);
        foreach (var aufgabe in aufgaben)
        {
            var falsche = Falsche(aufgabe).ToList();
            Assert.True(falsche.Count(f => f.Fehler.Count == 1) >= Math.Min(falsche.Count, 1) &&
                        falsche.Count(f => f.Fehler.Count == 1) >= (falsche.Count) / 2 - 1);
            if (aufgabe.Art == VokalArt.CkTz)
                Assert.Contains(aufgabe.Optionen, o => o.Contains("kk") || o.Contains("zz"));
        }
        Assert.Contains(aufgaben, a => a.Art == VokalArt.CkTz);
        Assert.Contains(aufgaben, a => Falsche(a).Any(f => f.Fehler.Count >= 3));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RealWords_OnlyWithTheRiddle(int stufe)
    {
        var aufgaben = Viele(stufe, mastery: 1);
        Assert.DoesNotContain(aufgaben, a => !a.MitRaetsel && a.Fehlerarten.Values.Contains("echt"));
        Assert.Contains(aufgaben, a => a.MitRaetsel && a.Fehlerarten.Values.Contains("echt"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Generate_ShowsTheRiddleAboutHalfTheTime(int stufe)
    {
        var aufgaben = Viele(stufe);
        var anteil = aufgaben.Count(a => a.MitRaetsel) / (double)aufgaben.Count;
        Assert.InRange(anteil, 0.4, 0.6);
        Assert.All(aufgaben.Where(a => a.MitRaetsel), a => Assert.Equal(Wort(a.Richtig).Hinweise, a.Hinweise));
    }

    [Fact]
    public void Punkte_RiddlePaysMore_KnownWordAndWrongPickPayLess()
    {
        var wort = Wort("Biene");
        var ohne = new VokalAufgabe("Biene", wort.Art, [], ["Bine", "Biene", "Binne"],
            new Dictionary<string, string> { ["Bine"] = "zeichen", ["Biene"] = "keine", ["Binne"] = "laenge" });
        var mit = ohne with { Hinweise = wort.Hinweise };

        Assert.True(VokalPunkte.Berechne(mit, 0, false) > VokalPunkte.Berechne(ohne, 0, false));
        Assert.True(VokalPunkte.Berechne(mit, 1, false) < VokalPunkte.Berechne(mit, 0, false));
        Assert.True(VokalPunkte.Berechne(mit, 0, true) < VokalPunkte.Berechne(mit, 0, false));
        Assert.True(VokalPunkte.Berechne(ohne, 1, true) >= VokalPunkte.Min);
    }

    [Fact]
    public void Beobachtung_LogsArtModusAndTheFehlerartOfTheAnswerAndEveryOption()
    {
        var aufgabe = Vokallaenge.Generate(1, 0.5f, new Random(1)) is var a && a.MitRaetsel ? a : a with { Hinweise = Wort(a.Richtig).Hinweise };
        var falsch = aufgabe.Optionen.First(o => o != aufgabe.Richtig);
        var daten = VokalBeobachtung.Fuer(aufgabe, falsch, tonDa: false);

        Assert.Equal(aufgabe.Richtig, daten.Ziel);
        Assert.Equal(falsch, daten.Antwort);
        Assert.Equal(aufgabe.Optionen, daten.Optionen);
        Assert.True(daten.MindestLeseMs > 3 * 250);
        Assert.Equal(aufgabe.Art.ToString(), daten.Werte!["art"]);
        Assert.Equal("raetsel", daten.Werte["modus"]);
        Assert.Equal("nein", daten.Werte["ton"]);
        Assert.Equal(aufgabe.Fehlerarten[falsch], daten.Werte["fehlerart"]);
        Assert.Contains($"{falsch}={aufgabe.Fehlerarten[falsch]}", daten.Werte["fehlerarten"]);
    }
}
