using Kidz2Learn.Entities;

namespace Kidz2Learn.Model.Lesen;

public enum Wortart
{
    Nomen,
    Verb,
    Adjektiv,
    WoWort,
    Fuerwort,
    Begleiter,
    Zahlwort
}

/// <param name="Text">In lower case, so capitalization gives nothing away.</param>
/// <param name="Artikel">The singular article of a noun, null for every other word.</param>
public sealed record ArtikelWort(string Text, Wortart Art, string? Artikel);

/// <summary>
///     Either both articles of a noun, or "kein Nomen" - plainly, or by naming the
///     <see cref="Wortart" /> for bonus points.
/// </summary>
public sealed record ArtikelAntwort(
    string? Einzahl = null,
    string? Mehrzahl = null,
    bool KeinNomen = false,
    Wortart? Wortart = null);

/// <summary>
///     Rules of the "Artikel-Turbo" (skill <c>read_article</c>, <c>ArtikelTurboView</c>): one word at
///     a time, article of the singular and of the plural, or "kein Nomen", for <see cref="Dauer" />.
///     A word stays until it is right, without telling what was wrong; the round is scored once at
///     the end. Words, word classes and articles come from <see cref="WordMeta.Data" />.
/// </summary>
public static class ArtikelTurbo
{
    public static readonly TimeSpan Dauer = TimeSpan.FromSeconds(45);

    public const string Mehrzahlartikel = "die";
    public static readonly IReadOnlyList<string> Artikel = ["der", "die", "das"];

    /// <summary>Wrong attempts at one word after which it may be skipped.</summary>
    public const int FehlversucheBisUeberspringen = 2;

    /// <summary>A round with fewer solved words doesn't count as solved.</summary>
    public const int MindestWoerter = 5;

    /// <summary>
    ///     The word classes the child can name, from the <see cref="WordMeta" /> tags to the button.
    ///     Adverbs and prepositions share the "Wo-Wort": a single word hardly tells them apart.
    ///     Verbs come first: a lower-case word that is a verb counts as one, though almost every verb
    ///     can be used as a noun.
    /// </summary>
    public static readonly IReadOnlyList<(string[] Tags, Wortart Art, string Name)> Wortarten =
    [
        (["verb"], Wortart.Verb, "Tu-Wort (Verb)"),
        (["adj"], Wortart.Adjektiv, "Wie-Wort (Adjektiv)"),
        (["adv", "prep"], Wortart.WoWort, "Wo-Wort"),
        (["pron"], Wortart.Fuerwort, "Ersatz-Wort (Fürwort)"),
        (["det"], Wortart.Begleiter, "Begleiter (mein, dein)"),
        (["num"], Wortart.Zahlwort, "Wie-viel-Wort (Zahlwort)")
    ];

    /// <summary>
    ///     Nouns with an "artikel-…" tag and words of another class. Left out: nouns without that tag
    ///     (no plural, two genders, or readable as another word class) and words tagged "mehrdeutig".
    /// </summary>
    public static readonly IReadOnlyList<ArtikelWort> Woerter = WordMeta.Data
        .Select(w => Einordnen(w.Key.ToLowerInvariant(), w.Value.Tags))
        .OfType<ArtikelWort>()
        .DistinctBy(w => w.Text)
        .ToList();

    private static ArtikelWort? Einordnen(string text, string[] tags)
    {
        if (tags.Contains("mehrdeutig"))
            return null;
        var artikel = Artikel.FirstOrDefault(a => tags.Contains($"artikel-{a}"));
        if (artikel is not null)
            return new ArtikelWort(text, Wortart.Nomen, artikel);
        foreach (var (wortartTags, art, _) in Wortarten)
            if (wortartTags.Any(tags.Contains))
                return new ArtikelWort(text, art, null);
        return null;
    }

    /// <summary>
    ///     7 of 10 words are nouns, der/die/das equally often; of the others a third are verbs, a
    ///     third adjectives, a third the remaining classes. Never a word twice in a round.
    /// </summary>
    public static ArtikelWort Naechstes(Random rng, ISet<string> gezeigt)
    {
        Func<ArtikelWort, bool> gruppe;
        if (rng.Next(10) < 7)
        {
            var artikel = Artikel[rng.Next(Artikel.Count)];
            gruppe = w => w.Artikel == artikel;
        }
        else
        {
            gruppe = rng.Next(3) switch
            {
                0 => w => w.Art == Wortart.Verb,
                1 => w => w.Art == Wortart.Adjektiv,
                _ => w => w.Art is not (Wortart.Nomen or Wortart.Verb or Wortart.Adjektiv)
            };
        }

        var pool = Woerter.Where(w => gruppe(w) && !gezeigt.Contains(w.Text)).ToList();
        if (pool.Count == 0)
            pool = Woerter.Where(gruppe).ToList();
        var wort = pool[rng.Next(pool.Count)];
        gezeigt.Add(wort.Text);
        return wort;
    }

    /// <summary>For a non-noun any "kein Nomen" answer is right, whichever class it names.</summary>
    public static bool Richtig(ArtikelWort wort, ArtikelAntwort antwort)
    {
        return wort.Art == Wortart.Nomen
            ? !antwort.KeinNomen && antwort.Einzahl == wort.Artikel && antwort.Mehrzahl == Mehrzahlartikel
            : antwort.KeinNomen;
    }

    /// <summary>
    ///     For a solved word: 2 points at the first attempt, else 1, plus 1 bonus point for naming the
    ///     word class.
    /// </summary>
    public static (int Basis, int Bonus) Punkte(ArtikelWort wort, ArtikelAntwort antwort, int fehlversuche)
    {
        return (fehlversuche == 0 ? 2 : 1, antwort.Wortart == wort.Art ? 1 : 0);
    }

    /// <summary>
    ///     At least <see cref="MindestWoerter" /> solved, and three quarters of all finished words
    ///     (solved or skipped) solved at the first attempt.
    /// </summary>
    public static bool Geschafft(int ersterVersuch, int geschafft, int uebersprungen)
    {
        return geschafft >= MindestWoerter && 4 * ersterVersuch >= 3 * (geschafft + uebersprungen);
    }

    /// <summary>One attempt (or a skip, without <paramref name="antwort" />) as it is logged.</summary>
    public static BeobachtungsItem Item(ArtikelWort wort, ArtikelAntwort? antwort, int ms)
    {
        var ergebnis = antwort is null ? "uebersprungen" : Richtig(wort, antwort) ? "richtig" : "falsch";
        var soll = wort.Art == Wortart.Nomen ? $"{wort.Artikel}/{Mehrzahlartikel}" : $"{wort.Art}";
        var gewaehlt = antwort is null ? null
            : !antwort.KeinNomen ? $"{antwort.Einzahl}/{antwort.Mehrzahl}"
            : antwort.Wortart?.ToString() ?? "kein Nomen";
        return new BeobachtungsItem(wort.Text, null, ergebnis, ms, Soll: soll, Antwort: gewaehlt);
    }
}
