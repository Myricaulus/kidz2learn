namespace Kidz2Learn.Model.Lesen;

public enum KnobelArt
{
    /// <summary>"Wo ist es jetzt?" - a thing is carried from place to place.</summary>
    Wanderung,

    /// <summary>"Wer hat was?" - three figures, three things, clues that rule out.</summary>
    Zuordnung,

    /// <summary>"Wer ist vorne?" - comparisons to be chained.</summary>
    Vergleich
}

/// <summary>Payload of a "Knobelgeschichte": a few short sentences, one per line, and a question.</summary>
/// <param name="FrageArt">
///     What kind of question it is, for the logged data: "jetzt" / "zuerst" / "vorher" (Wanderung),
///     "was" / "wer" (Zuordnung), "meist" / "wenigst" (Vergleich).
/// </param>
public sealed record Knobelei(
    KnobelArt Art,
    int Stufe,
    IReadOnlyList<string> Saetze,
    string Frage,
    string FrageArt,
    IReadOnlyList<string> Optionen,
    string Richtig);

/// <summary>
///     Generated short stories with exactly one solution, which can only be found by reading: the
///     options are everything the story names, and which sentences matter is decided by the
///     question, by little words ("nicht", "kein", "bevor") or by having to combine sentences.
///     Three kinds (<see cref="KnobelArt" />) in three levels each.
/// </summary>
public static class Knobelgeschichten
{
    public const int Stufen = 3;

    /// <param name="Wo">"im Korb" - where something lies.</param>
    /// <param name="Wohin">"in den Korb" - where it is taken.</param>
    private sealed record Ort(string Name, string Wo, string Wohin);

    /// <param name="Der">Nominative article.</param>
    /// <param name="Den">Accusative article.</param>
    /// <param name="Kein">Accusative of "kein".</param>
    /// <param name="Ihn">Accusative pronoun.</param>
    private sealed record Ding(string Name, string Der, string Den, string Kein, string Ihn);

    /// <param name="Mehr">"schneller"; <paramref name="Weniger" /> is the reverse direction ("langsamer").</param>
    private sealed record Eigenschaft(string Mehr, string Weniger, string AmMeisten, string AmWenigsten);

    private static readonly Ort[] Orte =
    [
        new("Korb", "im Korb", "in den Korb"),
        new("Bett", "unter dem Bett", "unter das Bett"),
        new("Garten", "im Garten", "in den Garten"),
        new("Schrank", "im Schrank", "in den Schrank"),
        new("Tisch", "auf dem Tisch", "auf den Tisch"),
        new("Kiste", "in der Kiste", "in die Kiste"),
        new("Keller", "im Keller", "in den Keller"),
        new("Baum", "unter dem Baum", "unter den Baum")
    ];

    private static Ding Er(string name) => new(name, "der", "den", "keinen", "ihn");
    private static Ding Sie(string name) => new(name, "die", "die", "keine", "sie");
    private static Ding Es(string name) => new(name, "das", "das", "kein", "es");

    private static readonly Ding[] Dinge =
    [
        Er("Ball"), Er("Schlüssel"), Er("Keks"), Er("Stein"), Er("Apfel"), Er("Pilz"),
        Sie("Nuss"), Sie("Puppe"), Sie("Blume"), Sie("Birne"),
        Es("Buch"), Es("Ei")
    ];

    private static readonly Eigenschaft[] Eigenschaften =
    [
        new("schneller", "langsamer", "am schnellsten", "am langsamsten"),
        new("größer", "kleiner", "am größten", "am kleinsten"),
        new("älter", "jünger", "am ältesten", "am jüngsten"),
        new("stärker", "schwächer", "am stärksten", "am schwächsten")
    ];

    public static Knobelei Generate(KnobelArt art, int stufe, Random rng)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stufe, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stufe, Stufen);
        return art switch
        {
            KnobelArt.Wanderung => Wanderung(stufe, rng),
            KnobelArt.Zuordnung => Zuordnung(stufe, rng),
            _ => Vergleich(stufe, rng)
        };
    }

    /// <summary>
    ///     Where the thing lies, then one carrier per level ("stufe" moves). Asks for the place now,
    ///     at first, or - half the time from level 2 on - before one of the later carriers came.
    /// </summary>
    private static Knobelei Wanderung(int stufe, Random rng)
    {
        var ding = Pick(Dinge, 1, rng)[0];
        var orte = Pick(Orte, stufe + 1, rng);
        var figuren = Pick(Rechengeschichten.Figuren, stufe, rng);

        var saetze = new List<string> { $"{Gross(ding.Der)} {ding.Name} liegt {orte[0].Wo}." };
        for (var i = 0; i < figuren.Count; i++)
        {
            var wer = figuren[i].Nominativ;
            saetze.Add(i == 0
                ? $"{Gross(wer)} bringt {ding.Ihn} {orte[1].Wohin}."
                : $"{(i == 1 ? "Dann" : "Danach")} bringt {wer} {ding.Ihn} {orte[i + 1].Wohin}.");
        }

        var das = $"{ding.Der} {ding.Name}";
        string frage, frageArt;
        Ort richtig;
        if (stufe > 1 && rng.Next(2) == 0)
        {
            var i = rng.Next(1, stufe);
            (frage, frageArt, richtig) = ($"Wo war {das}, bevor {figuren[i].Nominativ} {ding.Ihn} weggebracht hat?",
                "vorher", orte[i]);
        }
        else if (rng.Next(2) == 0)
        {
            (frage, frageArt, richtig) = ($"Wo ist {das} jetzt?", "jetzt", orte[^1]);
        }
        else
        {
            (frage, frageArt, richtig) = ($"Wo war {das} zuerst?", "zuerst", orte[0]);
        }

        // Every place of the story, filled up to four with places it doesn't mention.
        var optionen = orte.Concat(Pick(Orte.Except(orte).ToList(), Math.Max(0, 4 - orte.Count), rng))
            .Select(o => o.Name);
        return new Knobelei(KnobelArt.Wanderung, stufe, saetze, frage, frageArt, Shuffle(optionen, rng),
            richtig.Name);
    }

    /// <summary>
    ///     Figures a, b, c and things x, y, z. Level 1: two plain statements, the third pairing is
    ///     asked. Level 2: one statement and one "kein". Level 3: three "kein", two of them about the
    ///     same figure with a pronoun - the question needs all three.
    /// </summary>
    private static Knobelei Zuordnung(int stufe, Random rng)
    {
        var figuren = Pick(Rechengeschichten.Figuren, 3, rng);
        var dinge = Pick(Dinge, 3, rng);
        var (a, b, c) = (figuren[0], figuren[1], figuren[2]);
        var (x, y, z) = (dinge[0], dinge[1], dinge[2]);

        string Hat(Figur wer, Ding was) => $"{Gross(wer.Nominativ)} hat {was.Den} {was.Name}.";
        string HatKein(Figur wer, Ding was) => $"{Gross(wer.Nominativ)} hat {was.Kein} {was.Name}.";

        var saetze = new List<string>
        {
            $"{Liste(Shuffle(figuren.Select(Name), rng))} haben je ein Ding: {Liste(Shuffle(dinge.Select(d => d.Name), rng))}."
        };

        // Who has what, as far as the question may ask for it: only pairings no single clue gives away.
        List<(Figur Wer, Ding Was)> fragbar;
        switch (stufe)
        {
            case 1:
                saetze.AddRange(Shuffle([Hat(a, x), Hat(b, y)], rng));
                fragbar = [(c, z)];
                break;
            case 2:
                // a has x, b has not y -> b has z, c has y.
                saetze.AddRange(Shuffle([Hat(a, x), HatKein(b, y)], rng));
                fragbar = [(b, z), (c, y)];
                break;
            default:
                // a has neither x nor y -> a has z; b has not y -> b has x.
                var ueberA = new[] { HatKein(a, x), $"{Gross(a.Pronomen)} hat auch {y.Kein} {y.Name}." };
                var ueberB = HatKein(b, y);
                saetze.AddRange(rng.Next(2) == 0 ? [.. ueberA, ueberB] : [ueberB, .. ueberA]);
                fragbar = [(b, x)];
                break;
        }

        var (wer, was) = fragbar[rng.Next(fragbar.Count)];
        return rng.Next(2) == 0
            ? new Knobelei(KnobelArt.Zuordnung, stufe, saetze, $"Was hat {wer.Nominativ}?", "was",
                Shuffle(dinge.Select(d => d.Name), rng), was.Name)
            : new Knobelei(KnobelArt.Zuordnung, stufe, saetze, $"Wer hat {was.Den} {was.Name}?", "wer",
                Shuffle(figuren.Select(Name), rng), Name(wer));
    }

    /// <summary>
    ///     A chain of comparisons, in shuffled order. Level 1: two sentences with the same word;
    ///     level 2: two, one of them turned around ("schneller" / "langsamer"); level 3: four figures,
    ///     three sentences, both directions.
    /// </summary>
    private static Knobelei Vergleich(int stufe, Random rng)
    {
        var eigenschaft = Eigenschaften[rng.Next(Eigenschaften.Length)];
        var reihe = Pick(Rechengeschichten.Figuren, stufe == 3 ? 4 : 3, rng);

        var glieder = reihe.Count - 1;
        bool[] umgedreht;
        if (stufe == 1)
        {
            umgedreht = Enumerable.Repeat(rng.Next(2) == 0, glieder).ToArray();
        }
        else
        {
            do umgedreht = Enumerable.Range(0, glieder).Select(_ => rng.Next(2) == 0).ToArray();
            while (umgedreht.Distinct().Count() == 1);
        }

        var saetze = Enumerable.Range(0, glieder).Select(i => umgedreht[i]
            ? $"{Gross(reihe[i + 1].Nominativ)} ist {eigenschaft.Weniger} als {reihe[i].Nominativ}."
            : $"{Gross(reihe[i].Nominativ)} ist {eigenschaft.Mehr} als {reihe[i + 1].Nominativ}.");

        var meist = rng.Next(2) == 0;
        return new Knobelei(KnobelArt.Vergleich, stufe, Shuffle(saetze, rng),
            $"Wer ist {(meist ? eigenschaft.AmMeisten : eigenschaft.AmWenigsten)}?", meist ? "meist" : "wenigst",
            Shuffle(reihe.Select(Name), rng), Name(meist ? reihe[0] : reihe[^1]));
    }

    /// <summary>"der Igel" -> "Igel".</summary>
    private static string Name(Figur figur) => figur.Nominativ[(figur.Nominativ.IndexOf(' ') + 1)..];

    private static string Liste(IReadOnlyList<string> teile) =>
        $"{string.Join(", ", teile.Take(teile.Count - 1))} und {teile[^1]}";

    private static List<T> Pick<T>(IReadOnlyList<T> von, int anzahl, Random rng) =>
        von.OrderBy(_ => rng.Next()).Take(anzahl).ToList();

    private static List<T> Shuffle<T>(IEnumerable<T> werte, Random rng) => werte.OrderBy(_ => rng.Next()).ToList();

    private static string Gross(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
