using System.Text.RegularExpressions;
using Kidz2Learn.Model;
using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Tasks;
using Xunit;

namespace Kidz2Learn.Tests;

/// <summary>
///     The tests solve every story from its German text alone - independent of how it was generated -
///     and check that there is exactly one solution and which sentences it takes.
/// </summary>
public class KnobelgeschichtenTests
{
    private const int Laeufe = 600;

    private static IEnumerable<Knobelei> Viele(KnobelArt art, int stufe)
    {
        var rng = new Random(1000 * (int)art + stufe);
        return Enumerable.Range(0, Laeufe).Select(_ => Knobelgeschichten.Generate(art, stufe, rng));
    }

    public static TheoryData<KnobelArt, int> Alle()
    {
        var daten = new TheoryData<KnobelArt, int>();
        foreach (var art in Enum.GetValues<KnobelArt>())
        foreach (var stufe in new[] { 1, 2, 3 })
            daten.Add(art, stufe);
        return daten;
    }

    [Theory]
    [MemberData(nameof(Alle))]
    public void EveryStory_OffersItsAnswer_AmongDistinctOptions(KnobelArt art, int stufe)
    {
        Assert.All(Viele(art, stufe), k =>
        {
            Assert.Contains(k.Richtig, k.Optionen);
            Assert.Equal(k.Optionen.Count, k.Optionen.Distinct().Count());
            Assert.InRange(k.Optionen.Count, 3, 4);
            Assert.EndsWith("?", k.Frage);
            Assert.All(k.Saetze, s => Assert.True(char.IsUpper(s[0]) && s.EndsWith('.'), s));
        });
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(3, 4)]
    public void Wanderung_IsSolvedByFollowingTheSentences(int stufe, int saetze)
    {
        var frageArten = new HashSet<string>();
        foreach (var k in Viele(KnobelArt.Wanderung, stufe))
        {
            Assert.Equal(saetze, k.Saetze.Count);
            // The place is the noun each sentence ends with.
            var orte = k.Saetze.Select(s => s.TrimEnd('.').Split(' ')[^1]).ToList();
            Assert.Equal(orte.Count, orte.Distinct().Count());
            Assert.All(orte, o => Assert.Contains(o, k.Optionen));
            Assert.Equal(4, k.Optionen.Count);

            frageArten.Add(k.FrageArt);
            var erwartet = k.FrageArt switch
            {
                "jetzt" => orte[^1],
                "zuerst" => orte[0],
                _ => orte[Bringer(k) - 1]
            };
            Assert.Equal(erwartet, k.Richtig);
        }

        Assert.Equal(stufe == 1 ? 2 : 3, frageArten.Count);
    }

    /// <summary>Index of the sentence about whoever the "bevor" question names; never the first carrier.</summary>
    private static int Bringer(Knobelei k)
    {
        var wer = Regex.Match(k.Frage, @"bevor ((der|die) \w+) ").Groups[1].Value;
        var index = k.Saetze.ToList().FindIndex(s => s.Contains($"bringt {wer} ", StringComparison.Ordinal));
        Assert.True(index >= 2, $"{k.Frage} / {string.Join(" ", k.Saetze)}");
        return index;
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 2)]
    [InlineData(3, 3)]
    public void Zuordnung_HasOneSolution_AndNeedsEveryClue(int stufe, int hinweise)
    {
        var frageArten = new HashSet<string>();
        foreach (var k in Viele(KnobelArt.Zuordnung, stufe))
        {
            frageArten.Add(k.FrageArt);
            Assert.Equal(hinweise + 1, k.Saetze.Count);
            Assert.Equal(3, k.Optionen.Count);
            var clues = Clues(k.Saetze.Skip(1));

            Assert.Equal([k.Richtig], Antworten(k, clues));
            for (var weg = 0; weg < clues.Count; weg++)
                Assert.True(Antworten(k, clues.Where((_, i) => i != weg).ToList()).Count > 1,
                    $"{string.Join(" ", k.Saetze)} {k.Frage} needs no clue {weg + 1}");
        }

        Assert.Equal(2, frageArten.Count);
    }

    private sealed record Clue(string Wer, string Ding, bool Hat);

    private static List<Clue> Clues(IEnumerable<string> saetze)
    {
        var clues = new List<Clue>();
        var zuletzt = "";
        foreach (var satz in saetze)
        {
            var m = Regex.Match(satz, @"^(?:(?:Der|Die) (\w+)|Er|Sie) hat (?:auch )?(den|die|das|keinen|keine|kein) (\w+)\.$");
            Assert.True(m.Success, satz);
            if (m.Groups[1].Success)
                zuletzt = m.Groups[1].Value;
            clues.Add(new Clue(zuletzt, m.Groups[3].Value, !m.Groups[2].Value.StartsWith('k')));
        }

        return clues;
    }

    /// <summary>Every answer the question can have under some assignment that satisfies the clues.</summary>
    private static List<string> Antworten(Knobelei k, IReadOnlyList<Clue> clues)
    {
        var intro = Regex.Match(k.Saetze[0], @"^(\w+), (\w+) und (\w+) haben je ein Ding: (\w+), (\w+) und (\w+)\.$");
        Assert.True(intro.Success, k.Saetze[0]);
        var figuren = new[] { 1, 2, 3 }.Select(i => intro.Groups[i].Value).ToList();
        var dinge = new[] { 4, 5, 6 }.Select(i => intro.Groups[i].Value).ToList();
        var gefragt = k.Frage.TrimEnd('?').Split(' ')[^1];

        int[][] verteilungen = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
        return verteilungen
            .Select(v => figuren.Select((f, i) => (f, d: dinge[v[i]])).ToDictionary(p => p.f, p => p.d))
            .Where(v => clues.All(c => (v[c.Wer] == c.Ding) == c.Hat))
            .Select(v => k.FrageArt == "was" ? v[gefragt] : v.Single(p => p.Value == gefragt).Key)
            .Distinct()
            .ToList();
    }

    [Theory]
    [InlineData(1, 2, 3)]
    [InlineData(2, 2, 3)]
    [InlineData(3, 3, 4)]
    public void Vergleich_HasOneSolution_AndNeedsEverySentence(int stufe, int saetze, int figuren)
    {
        var frageArten = new HashSet<string>();
        foreach (var k in Viele(KnobelArt.Vergleich, stufe))
        {
            frageArten.Add(k.FrageArt);
            Assert.Equal(saetze, k.Saetze.Count);
            Assert.Equal(figuren, k.Optionen.Count);

            var paare = k.Saetze.Select(Paar).ToList();
            var woerter = k.Saetze.Select(s => s.Split(' ')[3]).Distinct().Count();
            Assert.Equal(stufe == 1 ? 1 : 2, woerter);

            Assert.Equal([k.Richtig], Extreme(k, paare));
            for (var weg = 0; weg < paare.Count; weg++)
                Assert.True(Extreme(k, paare.Where((_, i) => i != weg).ToList()).Count > 1,
                    $"{string.Join(" ", k.Saetze)} {k.Frage} needs no sentence {weg + 1}");
        }

        Assert.Equal(2, frageArten.Count);
    }

    /// <summary>(more, less) of one comparison.</summary>
    private static (string Mehr, string Weniger) Paar(string satz)
    {
        var m = Regex.Match(satz, @"^(?:Der|Die) (\w+) ist (\w+) als (?:der|die) (\w+)\.$");
        Assert.True(m.Success, satz);
        var umgedreht = m.Groups[2].Value is "langsamer" or "kleiner" or "jünger" or "schwächer";
        return umgedreht ? (m.Groups[3].Value, m.Groups[1].Value) : (m.Groups[1].Value, m.Groups[3].Value);
    }

    /// <summary>Who can come first (or last) in some order that satisfies every comparison.</summary>
    private static List<string> Extreme(Knobelei k, IReadOnlyList<(string Mehr, string Weniger)> paare)
    {
        return Reihenfolgen(k.Optionen.ToList())
            .Where(r => paare.All(p => r.IndexOf(p.Mehr) < r.IndexOf(p.Weniger)))
            .Select(r => k.FrageArt == "meist" ? r[0] : r[^1])
            .Distinct()
            .ToList();
    }

    private static IEnumerable<List<string>> Reihenfolgen(List<string> rest) =>
        rest.Count == 0
            ? [[]]
            : rest.SelectMany(erste => Reihenfolgen(rest.Where(x => x != erste).ToList())
                .Select(r => r.Prepend(erste).ToList()));

    [Fact]
    public void TheThreeKinds_HaveThreeLevelsEach_AsOneGroup()
    {
        Assert.Equal(9, TaskRegistry.AllKnobel.Count);
        Assert.All(TaskRegistry.AllKnobel, d => Assert.Equal([Skill.ReadLogicStory], d.Skills));
        Assert.All(TaskRegistry.AllKnobel.GroupBy(d => d.DifficultyLevel), g => Assert.Equal(3, g.Count()));
    }

    [Fact]
    public void Observation_KeepsTheWholeStory()
    {
        var k = Knobelgeschichten.Generate(KnobelArt.Zuordnung, 3, new Random(5));

        var daten = Knobelbeobachtung.Fuer(k, k.Optionen[0]);

        Assert.Equal(k.Richtig, daten.Ziel);
        Assert.Equal(string.Join(" ", k.Saetze), daten.Werte!["text"]);
        Assert.Equal(k.Frage, daten.Werte["frage"]);
        Assert.True(daten.MindestLeseMs > 0);
    }
}
