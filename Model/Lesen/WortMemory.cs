using Kidz2Learn.Entities;
using Kidz2Learn.Model.Merkmale;

namespace Kidz2Learn.Model.Lesen;

/// <summary>One "Wörter-Memory": a family of look-alike nonsense words, each on two face-down cards.</summary>
/// <param name="Stufe">1 = four letters, only vowels differ; 2 = five letters; 3 = six or seven with ei/ie/eu/au.</param>
/// <param name="Woerter">One word per pair, all different, each one change away from at least one other.</param>
/// <param name="Karten">Every word twice, in the order the cards lie (row by row).</param>
/// <param name="ZielZuege">Turns to finish in for the full bonus (<see cref="WortMemory.Bonus" />).</param>
public sealed record WortMemoryAufgabe(int Stufe, IReadOnlyList<string> Woerter, IReadOnlyList<string> Karten,
    int ZielZuege)
{
    public int Paare => Woerter.Count;
}

/// <summary>One turn: two cards turned over and the child's verdict on them.</summary>
/// <param name="StelleA">Index of the first card in <see cref="WortMemoryAufgabe.Karten" />.</param>
/// <param name="Ms">Time from turning the second card to the verdict.</param>
public sealed record WortMemoryZug(int StelleA, int StelleB, string WortA, string WortB, bool AntwortGleich, int Ms)
{
    public bool Gleich => WortA == WortB;
    public bool Richtig => AntwortGleich == Gleich;
}

/// <summary>
///     Rules and generator of the "Wörter-Memory" (skill <c>read_word_memory</c>,
///     <c>WortMemoryView</c>): the child turns two cards, both words show large on top, and it
///     says "gleich" or "verschieden"; a pair judged "gleich" rightly leaves the board. The words
///     differ by one letter at a time (vowel, b/d/p/q, swapped neighbors, ei/ie ...), so only
///     reading every letter tells them apart. The kinds of change are spread evenly over each
///     family, so the reading profile can compare which of them the child takes for "gleich".
///     Every memory makes up a new family; the whole memory is one attempt for mastery.
/// </summary>
public static class WortMemory
{
    public const int Stufen = 3;

    /// <summary>Normal-level points per rightly judged turn.</summary>
    public const int PunkteProZug = 1;

    private const string Vokale = "aeiou";
    private const string Konsonanten = "bdfghklmnprstw";
    private const string Spiegelbar = "bdp";
    private const string Formbar = "nmhft";

    // Mostly ei and ie, so ei↔ie (Vokalfolge) comes up about as often as the other changes.
    private static readonly string[] Diphthonge = ["ei", "ie", "ei", "ie", "ei", "ie", "eu", "au"];
    private static readonly HashSet<string> Vokalpaare = ["ei", "ie", "eu", "au"];

    /// <summary>
    ///     C = consonant, V = vowel, S = b/d/p (mirrorable), F = n/m/h/f/t (look-alikes),
    ///     D = ei/ie/eu/au. S, F and D make sure the level's kinds of change are possible.
    /// </summary>
    private static readonly Dictionary<int, string[]> Muster = new()
    {
        [1] = ["CVCV"],
        [2] = ["SVFVC", "FVSVC", "SVCFV", "FVCSV"],
        [3] = ["SVCDCV", "CDSVCV", "SDCVC", "CVSDC"]
    };

    private static readonly Dictionary<char, char> SpiegelPaar = new()
        { ['b'] = 'd', ['d'] = 'b', ['p'] = 'q', ['q'] = 'p' };

    private static readonly Dictionary<char, string> FormPaare = new()
        { ['n'] = "mh", ['m'] = "n", ['h'] = "n", ['f'] = "t", ['t'] = "f" };

    private static readonly Dictionary<string, string[]> DiphthongErsatz = new()
        { ["ei"] = ["eu"], ["eu"] = ["ei", "au"], ["au"] = ["eu"] };

    private static readonly HashSet<string> Anlaute =
        ["bl", "br", "dr", "fl", "fr", "gl", "gr", "kl", "kn", "kr", "pl", "pr", "sp", "st", "tr"];

    private static readonly Lazy<HashSet<string>> Echte = new(() =>
        WordMeta.Data.Keys.Concat(LeseTurboWords.Echt).Concat(SilbenHammerWords.Data.Select(e => e.Word))
            .Select(w => w.ToLowerInvariant()).ToHashSet());

    /// <summary>The kinds of change a level's families are made of.</summary>
    public static IReadOnlyList<Fehlerart> ArtenFuer(int stufe) => stufe switch
    {
        1 => [Fehlerart.Vokal],
        2 => [Fehlerart.Vokal, Fehlerart.Spiegel, Fehlerart.Vertauschung, Fehlerart.Formaehnlich],
        _ => [Fehlerart.Vokal, Fehlerart.Spiegel, Fehlerart.Vertauschung, Fehlerart.Vokalfolge, Fehlerart.Diphthong]
    };

    /// <summary>Pairs on the board: more with the skill's mastery, 3-4 / 4-6 / 6-8 per level.</summary>
    public static int PaareFuer(int stufe, float mastery)
    {
        var mehr = (mastery >= 0.4f ? 1 : 0) + (mastery >= 0.7f ? 1 : 0);
        return stufe switch
        {
            1 => 3 + System.Math.Min(mehr, 1),
            2 => 4 + mehr,
            _ => 6 + mehr
        };
    }

    /// <summary>
    ///     Turns for the full bonus: 2.6 per pair at no mastery down to 1.8 at full - perfect memory
    ///     needs about 1.6.
    /// </summary>
    public static int ZielZuegeFuer(int paare, float mastery) =>
        (int)System.Math.Ceiling(paare * (2.6 - 0.8 * System.Math.Clamp(mastery, 0f, 1f)));

    /// <summary>Normal-level bonus at the end: one per pair within the target, half up to 1.5 times it.</summary>
    public static int Bonus(int paare, int zuege, int zielZuege) =>
        zuege <= zielZuege ? paare : 2 * zuege <= 3 * zielZuege ? (paare + 1) / 2 : 0;

    /// <summary>Solved for mastery when at most a quarter of the turns were judged wrong.</summary>
    public static bool Geschafft(int falsch, int zuege) => zuege > 0 && 4 * falsch <= zuege;

    public static WortMemoryAufgabe Generate(int stufe, float mastery, Random rng)
    {
        var paare = PaareFuer(stufe, mastery);
        for (var versuch = 0; versuch < 1000; versuch++)
        {
            if (Familie(stufe, paare, rng) is not { } woerter)
                continue;
            var karten = woerter.Concat(woerter).OrderBy(_ => rng.Next()).ToList();
            return new WortMemoryAufgabe(stufe, woerter, karten, ZielZuegeFuer(paare, mastery));
        }

        throw new InvalidOperationException($"No word family for level {stufe} with {paare} pairs");
    }

    /// <summary>
    ///     A base word, then one change at a time to any word of the family so far, always of the
    ///     kind used least yet among those still possible. Null when the base word runs out of changes.
    /// </summary>
    private static List<string>? Familie(int stufe, int paare, Random rng)
    {
        if (Basis(stufe, rng) is not { } basis)
            return null;
        List<string> woerter = [basis];
        var arten = ArtenFuer(stufe);
        var genutzt = arten.ToDictionary(a => a, _ => 0);
        while (woerter.Count < paare)
        {
            var moeglich = (from art in arten
                from wort in woerter
                from variante in Varianten(wort, art)
                where !woerter.Contains(variante) && Zulaessig(variante) &&
                      FehlerartRechner.Bestimme(wort, variante) == art
                select (Art: art, Wort: variante)).Distinct().ToList();
            if (moeglich.Count == 0)
                return null;
            var wenigste = moeglich.Min(m => genutzt[m.Art]);
            var auswahl = moeglich.Where(m => genutzt[m.Art] == wenigste).ToList();
            var (gewaehlt, neu) = auswahl[rng.Next(auswahl.Count)];
            woerter.Add(neu);
            genutzt[gewaehlt]++;
        }

        return woerter;
    }

    private static string? Basis(int stufe, Random rng)
    {
        var muster = Muster[stufe];
        for (var versuch = 0; versuch < 100; versuch++)
        {
            var wort = string.Concat(muster[rng.Next(muster.Length)].Select(stelle => stelle switch
            {
                'C' => Konsonanten[rng.Next(Konsonanten.Length)].ToString(),
                'V' => Vokale[rng.Next(Vokale.Length)].ToString(),
                'S' => Spiegelbar[rng.Next(Spiegelbar.Length)].ToString(),
                'F' => Formbar[rng.Next(Formbar.Length)].ToString(),
                _ => Diphthonge[rng.Next(Diphthonge.Length)]
            }));
            if (Zulaessig(wort))
                return wort;
        }

        return null;
    }

    /// <summary>Every word one change of <paramref name="art" /> away; not yet checked against the rules.</summary>
    private static IEnumerable<string> Varianten(string wort, Fehlerart art)
    {
        for (var i = 0; i < wort.Length; i++)
        {
            var c = wort[i];
            switch (art)
            {
                case Fehlerart.Vokal when Vokale.Contains(c):
                    foreach (var v in Vokale.Where(v => v != c))
                        yield return Ersetze(wort, i, v);
                    break;
                case Fehlerart.Spiegel when SpiegelPaar.TryGetValue(c, out var spiegel):
                    yield return Ersetze(wort, i, spiegel);
                    break;
                case Fehlerart.Formaehnlich when FormPaare.TryGetValue(c, out var formen):
                    foreach (var f in formen)
                        yield return Ersetze(wort, i, f);
                    break;
                case Fehlerart.Vertauschung when i + 1 < wort.Length && c != wort[i + 1]:
                    yield return Tausche(wort, i);
                    break;
                case Fehlerart.Vokalfolge when i + 1 < wort.Length && wort.Substring(i, 2) is "ei" or "ie":
                    yield return Tausche(wort, i);
                    break;
                case Fehlerart.Diphthong when i + 1 < wort.Length &&
                                              DiphthongErsatz.TryGetValue(wort.Substring(i, 2), out var ersatz):
                    foreach (var e in ersatz)
                        yield return string.Concat(wort.AsSpan(0, i), e, wort.AsSpan(i + 2));
                    break;
            }
        }
    }

    private static string Ersetze(string wort, int i, char c) => string.Concat(wort.AsSpan(0, i), c.ToString(), wort.AsSpan(i + 1));

    private static string Tausche(string wort, int i) =>
        string.Concat(wort.AsSpan(0, i), wort[i + 1].ToString(), wort[i].ToString(), wort.AsSpan(i + 2));

    /// <summary>
    ///     Reads like German and isn't a real word: vowels alone or as ei/ie/eu/au, at most two
    ///     consonants in a row, two at the start only as a German onset (bl, st ...), two at the
    ///     end only after l/m/n/r or as st/ft.
    /// </summary>
    public static bool Zulaessig(string wort)
    {
        if (wort.Length is < 4 or > 7 || WortMemorySperre.Woerter.Contains(wort) || Echte.Value.Contains(wort))
            return false;

        var start = 0;
        while (start < wort.Length)
        {
            var vokal = Vokale.Contains(wort[start]);
            var ende = start;
            while (ende < wort.Length && Vokale.Contains(wort[ende]) == vokal)
                ende++;
            var lauf = wort[start..ende];
            if (vokal && lauf.Length > 1 && !Vokalpaare.Contains(lauf))
                return false;
            if (!vokal && (lauf.Length > 2 ||
                           (lauf.Length == 2 && start == 0 && !Anlaute.Contains(lauf)) ||
                           (lauf.Length == 2 && ende == wort.Length && !"lmnr".Contains(lauf[0]) && lauf is not ("st" or "ft"))))
                return false;
            start = ende;
        }

        return true;
    }

    /// <summary>What a whole memory leaves for the reading profile: the board and every turn.</summary>
    public static BeobachtungsDaten Beobachtung(WortMemoryAufgabe aufgabe, IReadOnlyList<WortMemoryZug> zuege, int bonus) =>
        new(Werte: new Dictionary<string, string>
            {
                ["stufe"] = aufgabe.Stufe.ToString(),
                ["paare"] = aufgabe.Paare.ToString(),
                ["karten"] = string.Join(",", aufgabe.Karten),
                ["zuege"] = zuege.Count.ToString(),
                ["zielZuege"] = aufgabe.ZielZuege.ToString(),
                ["falsch"] = zuege.Count(z => !z.Richtig).ToString(),
                ["bonus"] = bonus.ToString()
            },
            Items:
            [
                .. zuege.Select(z => new BeobachtungsItem(z.WortA, null, z.Richtig ? "richtig" : "falsch", z.Ms,
                    z.StelleA, Soll: z.WortB, Antwort: z.AntwortGleich ? "gleich" : "verschieden", Stelle2: z.StelleB))
            ]);
}
