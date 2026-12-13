using Kidz2Learn.Model;
using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Merkmale;
using Xunit;

namespace Kidz2Learn.Tests;

public class WortMemoryTests
{
    private static List<WortMemoryAufgabe> Viele(int stufe, float mastery = 0.5f, int anzahl = 300)
    {
        var rng = new Random(4711 + stufe);
        return Enumerable.Range(0, anzahl).Select(_ => WortMemory.Generate(stufe, mastery, rng)).ToList();
    }

    /// <summary>The kind of change between every two words of a family that differ by one change.</summary>
    private static IEnumerable<Fehlerart> Nachbarn(WortMemoryAufgabe a) =>
        from x in a.Woerter
        from y in a.Woerter
        where string.CompareOrdinal(x, y) < 0
        let art = FehlerartRechner.Bestimme(x, y)
        where WortMemory.ArtenFuer(a.Stufe).Contains(art)
        select art;

    [Theory]
    [InlineData(1, 0f, 3)]
    [InlineData(1, 0.6f, 4)]
    [InlineData(2, 0f, 4)]
    [InlineData(2, 0.5f, 5)]
    [InlineData(2, 0.9f, 6)]
    [InlineData(3, 0f, 6)]
    [InlineData(3, 0.9f, 8)]
    public void Board_HasEveryWordOfTheFamilyTwice(int stufe, float mastery, int paare)
    {
        foreach (var a in Viele(stufe, mastery, 100))
        {
            Assert.Equal(paare, a.Paare);
            Assert.Equal(paare, a.Woerter.Distinct().Count());
            Assert.Equal(2 * paare, a.Karten.Count);
            Assert.All(a.Woerter, w => Assert.Equal(2, a.Karten.Count(k => k == w)));
        }
    }

    [Theory]
    [InlineData(1, 4, 4)]
    [InlineData(2, 5, 5)]
    [InlineData(3, 6, 7)]
    public void Words_HaveTheLevelsLength_AndAreAllowed(int stufe, int min, int max)
    {
        foreach (var w in Viele(stufe).SelectMany(a => a.Woerter))
        {
            Assert.InRange(w.Length, min, max);
            Assert.True(WortMemory.Zulaessig(w), w);
            Assert.Equal(w, w.ToLowerInvariant());
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void NoWord_IsARealOneTheAppKnows(int stufe)
    {
        var echt = WordMeta.Data.Keys.Concat(LeseTurboWords.Echt).Concat(SilbenHammerWords.Data.Select(e => e.Word))
            .Select(w => w.ToLowerInvariant()).Concat(WortMemorySperre.Woerter).ToHashSet();
        Assert.DoesNotContain(Viele(stufe).SelectMany(a => a.Woerter), echt.Contains);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryWord_IsOneChangeFromAnother(int stufe)
    {
        foreach (var a in Viele(stufe))
        foreach (var w in a.Woerter)
            Assert.Contains(a.Woerter, x => x != w && WortMemory.ArtenFuer(stufe).Contains(FehlerartRechner.Bestimme(w, x)));
    }

    [Fact]
    public void Level1_OnlyChangesVowels()
    {
        foreach (var a in Viele(1))
        foreach (var x in a.Woerter)
        foreach (var y in a.Woerter.Where(y => y != x))
            Assert.All(Enumerable.Range(0, 4).Where(i => x[i] != y[i]), i => Assert.Contains(x[i], "aeiou"));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void KindsOfChange_AreSpreadEvenly(int stufe)
    {
        var arten = Viele(stufe).SelectMany(Nachbarn).ToList();
        foreach (var art in WortMemory.ArtenFuer(stufe))
        {
            var anteil = (double)arten.Count(a => a == art) / arten.Count;
            Assert.True(anteil >= 0.6 / WortMemory.ArtenFuer(stufe).Count, string.Join(", ", arten.GroupBy(x => x).Select(g => $"{g.Key} {g.Count()}")));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void EveryMemory_IsANewFamily(int stufe)
    {
        var familien = Viele(stufe, anzahl: 200).Select(a => string.Join(",", a.Woerter.Order())).ToList();
        Assert.True(familien.Distinct().Count() >= 195);
    }

    [Theory]
    [InlineData("lomin", true)]
    [InlineData("beilon", true)]
    [InlineData("lmoin", false)]  // onset "lm"
    [InlineData("loimn", false)]  // "oi" and coda "mn"
    [InlineData("baabo", false)]  // "aa"
    [InlineData("nase", false)]   // real word
    [InlineData("popo", false)]   // blocklist
    public void Zulaessig_KeepsGermanLookingNonsense(string wort, bool erwartet)
    {
        Assert.Equal(erwartet, WortMemory.Zulaessig(wort));
    }

    [Fact]
    public void TurnTarget_TightensWithMastery()
    {
        Assert.Equal(16, WortMemory.ZielZuegeFuer(6, 0f));
        Assert.Equal(11, WortMemory.ZielZuegeFuer(6, 1f));
        Assert.True(WortMemory.ZielZuegeFuer(8, 0.5f) < WortMemory.ZielZuegeFuer(8, 0.2f));
    }

    [Theory]
    [InlineData(10, 10, 6)]
    [InlineData(15, 10, 3)]
    [InlineData(16, 10, 0)]
    public void Bonus_FullWithinTarget_HalfUpToOneAndAHalfTimes(int zuege, int ziel, int bonus)
    {
        Assert.Equal(bonus, WortMemory.Bonus(6, zuege, ziel));
    }

    [Fact]
    public void Geschafft_AllowsAQuarterOfTheTurnsWrong()
    {
        Assert.True(WortMemory.Geschafft(3, 12));
        Assert.False(WortMemory.Geschafft(4, 12));
        Assert.False(WortMemory.Geschafft(0, 0));
    }

    [Fact]
    public void Beobachtung_KeepsBoardAndEveryTurn()
    {
        var a = new WortMemoryAufgabe(1, ["nina", "nino"], ["nina", "nino", "nino", "nina"], 6);
        List<WortMemoryZug> zuege =
        [
            new(0, 1, "nina", "nino", AntwortGleich: true, 900),
            new(0, 3, "nina", "nina", AntwortGleich: true, 700)
        ];
        var daten = WortMemory.Beobachtung(a, zuege, 2);

        Assert.Equal("nina,nino,nino,nina", daten.Werte!["karten"]);
        Assert.Equal("2", daten.Werte["zuege"]);
        Assert.Equal("1", daten.Werte["falsch"]);
        Assert.Equal("2", daten.Werte["bonus"]);
        var erster = daten.Items![0];
        Assert.Equal(("nina", "nino", "gleich", "falsch", 0, 1, 900),
            (erster.Text, erster.Soll, erster.Antwort, erster.Ergebnis, erster.Stelle, erster.Stelle2, erster.Ms));
        Assert.Equal("richtig", daten.Items[1].Ergebnis);
    }
}
