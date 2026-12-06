namespace Kidz2Learn.Model.Lesen;

/// <summary>How a word marks the length of its (first marked) vowel - the spelling rule a <see cref="VokalWort" /> trains.</summary>
public enum VokalArt
{
    /// <summary>Long i written "ie" (Biene).</summary>
    Ie,

    /// <summary>Long vowel with a lengthening h (Bühne, Kuh).</summary>
    DehnungsH,

    /// <summary>Long vowel written twice (Boot, Meer, Haar).</summary>
    Doppelvokal,

    /// <summary>Long vowel without any mark (Hose, Igel) - the most common case.</summary>
    Ohne,

    /// <summary>Long ä, with or without h (Bär, Mähne); wrong options also swap ä for e.</summary>
    Umlaut,

    /// <summary>Short vowel before a doubled consonant (Ball, Brille).</summary>
    Doppelkonsonant,

    /// <summary>Short vowel before ck or tz (Zucker, Katze).</summary>
    CkTz
}

/// <summary>A piece of a <see cref="VokalWort.Muster" />: fixed text, a vowel spot "[..]" or a consonant spot "{..}".</summary>
public sealed record Teil(string Text, bool Vokal, bool Konsonant);

/// <summary>
///     One word of "Wie schreibt man mich?". <see cref="Muster" /> marks every spot children
///     misspell. A vowel spot in brackets holds the vowel, its length mark and a doubled consonant
///     after a short vowel: "B[ie]ne", "B[üh]ne", "Br[ill]e", "K[atz]e", "[I]gel". A consonant spot
///     in braces holds a letter written differently than heard: d/t, b/p, g/k at the end, f/v/w,
///     a doubled consonant: "{F}[ah]{rr}[a]{d}", "{V}[o]gel". The first vowel spot gives
///     <see cref="Art" />. <see cref="Hinweise" /> are three riddle clues that never contain the word.
/// </summary>
public sealed record VokalWort(string Muster, string[] Hinweise)
{
    public IReadOnlyList<Teil> Teile { get; } = Vokallaenge.Zerlege(Muster);

    public string Wort => string.Concat(Teile.Select(t => t.Text));
    private string ErsterVokal => Teile.First(t => t.Vokal).Text;
    public VokalArt Art => Vokallaenge.ArtVon(ErsterVokal);
    public bool Lang => Art is not (VokalArt.Doppelkonsonant or VokalArt.CkTz);
}

/// <summary>
///     One way to write a word: <see cref="Fehler" /> names, spot by spot, what is wrong -
///     "laenge" (read with the other vowel length, can be heard), "zeichen" (other length mark),
///     "umlaut" (e for ä), "auslaut" (d/t, b/p, g/k), "fvw" (f/v/w), "doppelt" (single or doubled
///     consonant). Empty for the right spelling.
/// </summary>
public sealed record Schreibweise(string Text, IReadOnlyList<string> Fehler)
{
    public bool Hoerbar => Fehler.Contains("laenge");

    /// <summary>A real word (<see cref="Vokallaenge.EchteWoerter" />), offered only with the riddle.</summary>
    public bool Echt => Vokallaenge.EchteWoerter.Contains(Text);

    /// <summary>The kinds of mistake, in spot order, each once ("zeichen+auslaut").</summary>
    public string Art => string.Join("+", Fehler.Distinct());
}

/// <summary>Payload of a "Wie schreibt man mich?" task. <see cref="Hinweise" /> is empty without the riddle.</summary>
/// <param name="Fehlerarten">Per option, how it differs from the right spelling (see <see cref="Vokallaenge.Fehlerart" />).</param>
public sealed record VokalAufgabe(
    string Richtig,
    VokalArt Art,
    IReadOnlyList<string> Hinweise,
    IReadOnlyList<string> Optionen,
    IReadOnlyDictionary<string, string> Fehlerarten)
{
    public bool MitRaetsel => Hinweise.Count > 0;
}

/// <summary>
///     "Wie schreibt man mich?": pick the right spelling of a word among spellings that sound
///     (nearly) the same - Bine, Binne, Bihne, Biene; Farat, Vahrrad, Fahrrat. The wrong options are
///     every combination of the ways to write each marked spot of a <see cref="VokalWort" />. Half
///     the tasks show three riddle clues first, half only the options (the word is played when it
///     has a recording). Generated spellings that are real words (Beet for Bett, Hasse for Hase)
///     are offered only with the riddle, which decides. The skill's mastery adds options
///     (<see cref="Anzahl" />).
///     <list type="bullet">
///         <item>Level 1: one spot wrong per option, one option with the wrong vowel length (Binne), which can be heard, where the word has one.</item>
///         <item>Level 2: one or two spots wrong, nothing that can be heard - word image only.</item>
///         <item>Level 3: any combination (Faahrraat), ck/tz words; half the options still one spot off.</item>
///     </list>
/// </summary>
public static class Vokallaenge
{
    public const int Stufen = 3;

    private static VokalWort W(string muster, string h1, string h2, string h3)
    {
        return new VokalWort(muster, [h1, h2, h3]);
    }

    public static readonly IReadOnlyList<VokalWort> Alle =
    [
        // ie
        W("B[ie]ne", "Ich bin ein kleines Tier.", "Ich fliege von Blume zu Blume.", "Ich mache Honig."),
        W("{W}[ie]se", "Ich bin draußen.", "Ich bin grün.", "Auf mir wachsen Gras und Blumen."),
        W("Z[ie]ge", "Ich bin ein Tier.", "Ich habe Hörner und einen Bart.", "Ich meckere: Mäh!"),
        W("Br[ie]{f}", "Ich bin aus Papier.", "Man steckt mich in einen Umschlag.", "Der Postbote bringt mich."),
        W("Sp[ie]gel", "Ich hänge im Bad.", "Ich bin aus Glas.", "Wenn du in mich schaust, siehst du dich."),
        W("R[ie]se", "Mich gibt es im Märchen.", "Ich bin ein Mann.", "Ich bin so groß wie ein Haus."),
        W("{F}l[ie]ge", "Ich bin ein kleines Tier.", "Ich summe laut.", "Ich sitze gern auf deinem Essen."),
        W("Kn[ie]", "Ich bin ein Teil von deinem Körper.", "Ich bin in der Mitte vom Bein.",
            "Wenn du hinfällst, tue ich oft weh."),
        W("T[ie]r", "Ich lebe und atme.", "Ich bin kein Mensch und keine Pflanze.", "Hund und Katze sind so etwas."),
        W("L[ie]{d}", "Man kann mich singen.", "Ich habe eine Melodie.", "Im Kindergarten singt man mich."),
        W("Pap[ie]r", "Ich bin dünn und weiß.", "Man kann auf mir malen und schreiben.", "Ich werde aus Holz gemacht."),
        W("St[ie]fel", "Ich bin ein Schuh.", "Ich reiche bis zum Knie.", "Bei Regen trägst du mich aus Gummi."),

        // Dehnungs-h
        W("B[üh]ne", "Ich bin im Theater.", "Auf mir spielen Schauspieler.", "Alle Zuschauer schauen auf mich."),
        W("K[uh]", "Ich bin ein Tier.", "Ich lebe auf dem Bauernhof.", "Ich gebe Milch."),
        W("[Uh]r", "Ich hänge an der Wand oder am Arm.", "Ich habe Zeiger.", "Ich zeige dir die Zeit."),
        W("H[uh]n", "Ich bin ein Tier.", "Ich habe Federn.", "Ich lege Eier."),
        W("Z[ah]n", "Ich bin in deinem Mund.", "Ich bin weiß und hart.", "Du putzt mich jeden Abend."),
        W("St[uh]l", "Ich bin ein Möbel.", "Ich habe vier Beine.", "Man sitzt auf mir."),
        W("B[oh]ne", "Man kann mich essen.", "Ich bin grün.", "Ich wachse in einer Schote."),
        W("[Oh]r", "Ich bin an deinem Kopf.", "Du hast zwei von mir.", "Mit mir hörst du."),
        W("{F}[ah]ne", "Ich hänge an einer Stange.", "Ich bin aus Stoff.", "Ich flattere im Wind."),
        W("Sch[uh]", "Ich bin aus Leder oder Stoff.", "Du hast zwei von mir.", "Ich gehöre an deinen Fuß."),
        W("M[eh]l", "Ich bin weiß.", "Ich bin ein feines Pulver.", "Aus mir backt man Kuchen."),
        W("H[öh]le", "Ich bin in einem Berg.", "In mir ist es dunkel.", "Der Bär schläft im Winter in mir."),
        W("S[ah]ne", "Ich bin weiß und süß.", "Man schlägt mich steif.", "Ich gehöre auf den Kuchen."),
        W("M[öh]re", "Man kann mich essen.", "Ich bin orange.", "Der Hase knabbert gern an mir."),
        W("L[eh]rer", "Ich bin ein Mensch.", "Ich arbeite in der Schule.", "Ich bringe Kindern Lesen und Rechnen bei."),
        W("{F}[eh]ler", "Ich passiere, wenn man etwas falsch macht.", "Im Diktat streicht man mich rot an.",
            "Aus mir kann man lernen."),
        W("{W}[oh]nung", "Ich bin in einem großen Haus.", "Ich habe eine Küche, ein Bad und Zimmer.", "Eine Familie lebt in mir."),
        W("{F}[ah]{rr}[a]{d}", "Ich habe zwei Räder.", "Ich habe eine Klingel.", "Man tritt in die Pedale, dann geht es los."),

        // aa / ee / oo
        W("B[oo]{t}", "Ich fahre auf dem Wasser.", "Ich bin kleiner als ein Schiff.", "Man rudert mich."),
        W("M[ee]r", "Ich bin ganz viel Wasser.", "Ich bin salzig.", "Am Strand siehst du mich."),
        W("H[aa]r", "Ich wachse auf deinem Kopf.", "Man kann mich kämmen.", "Der Friseur schneidet mich."),
        W("T[ee]", "Man kann mich trinken.", "Ich bin heiß.", "Man macht mich aus Blättern."),
        W("Schn[ee]", "Ich falle vom Himmel.", "Ich bin weiß und kalt.", "Aus mir baut man einen Mann."),
        W("M[oo]s", "Ich wachse im Wald.", "Ich bin grün und weich.", "Ich wachse auf Steinen."),
        W("Z[oo]", "Ich bin ein großer Park.", "Viele Tiere wohnen in mir.", "Bei mir siehst du Löwen und Affen."),
        W("B[ee]re", "Man kann mich essen.", "Ich bin klein und rund.", "Ich wachse an einem Strauch."),
        W("F[ee]", "Mich gibt es im Märchen.", "Ich habe kleine Flügel.", "Ich kann zaubern."),
        W("B[ee]t", "Ich bin im Garten.", "In mir wachsen Blumen oder Salat.", "Der Gärtner gießt mich."),

        // long vowel without a mark
        W("{V}[o]gel", "Ich habe Federn und Flügel.", "Ich baue ein Nest.", "Ich singe im Baum."),
        W("{V}[a]ter", "Ich bin ein Mann.", "Ich habe Kinder.", "Man sagt auch Papa zu mir."),
        W("Z[u]{g}", "Ich fahre auf Schienen.", "Ich habe viele Wagen.", "Am Bahnhof steigt man in mich ein."),
        W("H[o]se", "Ich bin ein Kleidungsstück.", "Ich habe zwei Beine.", "Ich habe Taschen."),
        W("R[o]se", "Ich bin eine Blume.", "Ich bin oft rot.", "Ich habe Dornen."),
        W("[I]gel", "Ich bin ein Tier.", "Ich habe viele Stacheln.", "Ich rolle mich zu einer Kugel."),
        W("T[i]ger", "Ich bin ein Tier.", "Ich bin eine große Katze.", "Ich habe Streifen."),
        W("N[a]se", "Ich bin in deinem Gesicht.", "Ich bin zwischen deinen Augen.", "Mit mir riechst du."),
        W("H[a]se", "Ich bin ein Tier.", "Ich habe lange Ohren.", "Ich hoppele über die Wiese."),
        W("Br[o]{t}", "Man kann mich essen.", "Der Bäcker backt mich.", "Man schmiert Butter auf mich."),
        W("B[e]sen", "Ich habe einen langen Stiel.", "Die Hexe fliegt auf mir.", "Mit mir fegt man den Boden."),
        W("Bl[u]me", "Ich wachse im Garten.", "Ich bin bunt.", "Bienen fliegen zu mir."),

        // ä
        W("B[ä]r", "Ich bin ein großes Tier.", "Ich habe ein dickes Fell.", "Ich esse gern Honig."),
        W("K[ä]se", "Man kann mich essen.", "Ich bin gelb und habe manchmal Löcher.", "Die Maus mag mich."),
        W("K[ä]fer", "Ich bin ein kleines Tier.", "Ich habe sechs Beine.", "Ich krabbele und habe einen Panzer."),
        W("S[ä]ge", "Ich bin ein Werkzeug.", "Ich habe viele spitze Zähne.", "Mit mir schneidet man Holz."),
        W("M[äh]ne", "Das Pferd und der Löwe haben mich.", "Ich bin aus Haaren.", "Ich wachse am Hals."),
        W("Tr[ä]ne", "Ich bin ein Tropfen.", "Ich schmecke salzig.", "Ich laufe aus dem Auge, wenn du weinst."),

        // doubled consonant
        W("B[all]", "Man spielt mit mir.", "Ich bin rund.", "Man kickt mich ins Tor."),
        W("Br[ill]e", "Ich sitze auf deiner Nase.", "Ich habe zwei Gläser.", "Mit mir siehst du besser."),
        W("P[upp]e", "Ich bin ein Spielzeug.", "Ich sehe aus wie ein kleines Kind.", "Man kann mich anziehen."),
        W("T[ell]er", "Ich stehe auf dem Tisch.", "Ich bin rund und flach.", "Man isst von mir."),
        W("K[amm]", "Ich habe viele Zähne.", "Ich liege im Bad.", "Mit mir macht man die Haare ordentlich."),
        W("M[utt]er", "Ich bin eine Frau.", "Ich habe Kinder.", "Man sagt auch Mama zu mir."),
        W("T[ass]e", "Ich stehe auf dem Tisch.", "Ich habe einen Henkel.", "Man trinkt Kakao aus mir."),
        W("Schl[itt]en", "Ich bin für den Winter.", "Man setzt sich auf mich.", "Ich rutsche im Schnee den Berg hinunter."),
        W("Z[imm]er", "Ich bin ein Raum im Haus.", "Ich habe Wände, eine Tür und ein Fenster.", "Dein Bett steht in mir."),
        W("S[omm]er", "Ich bin eine Jahreszeit.", "Bei mir ist es warm.", "Bei mir hast du lange Ferien und gehst ins Freibad."),
        W("{W}[ass]er", "Man kann mich trinken.", "Ich bin nass.", "Fische schwimmen in mir."),
        W("L[öff]el", "Ich liege auf dem Tisch.", "Ich bin aus Metall.", "Mit mir isst man Suppe."),
        W("Kart[off]el", "Man kann mich essen.", "Ich wachse in der Erde.", "Aus mir macht man Pommes."),
        W("St[all]", "Ich bin ein Haus für Tiere.", "Ich rieche nach Heu.", "Die Kühe schlafen in mir."),
        W("B[ett]", "Ich stehe im Schlafzimmer.", "Ich habe ein Kissen und eine Decke.", "Nachts schläfst du in mir."),
        W("H[ütt]e", "Ich bin ein kleines Haus.", "Ich stehe im Wald oder auf dem Berg.", "Ich bin aus Holz."),

        // ck / tz
        W("K[atz]e", "Ich bin ein Tier.", "Ich mache Miau.", "Ich fange Mäuse."),
        W("Z[uck]er", "Ich bin weiß und süß.", "Ich bin im Kuchen.", "Zu viel von mir ist schlecht für die Zähne."),
        W("H[eck]e", "Ich wachse im Garten.", "Ich bin grün.", "Ich bin ein Zaun aus Pflanzen."),
        W("Sp[atz]", "Ich bin ein kleiner Vogel.", "Ich bin braun und grau.", "Ich piepse auf dem Dach."),
        W("M[ütz]e", "Ich bin ein Kleidungsstück.", "Ich bin aus Wolle.", "Ich halte im Winter deinen Kopf warm."),
        W("J[ack]e", "Ich bin ein Kleidungsstück.", "Ich habe Ärmel und einen Reißverschluss.", "Man zieht mich über den Pulli."),
        W("Schn[eck]e", "Ich bin ein Tier.", "Ich bin sehr langsam.", "Ich trage mein Haus auf dem Rücken.")
    ];

    /// <summary>
    ///     Generated spellings that are real words a child may know (Beet for Bett, Hasse for Hase,
    ///     Mehr for Meer) - every generated spelling checked against hunspell de_DE and the de_50k
    ///     list. They are wrong options only together with the riddle, which then decides.
    /// </summary>
    public static readonly IReadOnlySet<string> EchteWoerter = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Beet", "Bett", "Bot", "Hasse", "Hüte", "Kam", "Leerer", "Lid", "Mehr", "Nasse", "Risse", "Stahl"
    };

    /// <summary>
    ///     Generated spellings that are never offered: rare or old words, names and English words
    ///     (hunspell de_DE, WaveSplit/data/de_50k.txt) and words that don't belong in a kids' app.
    ///     Ziemer, Farad, Fahrrat and Lieht pass the dictionary too (rare words, hunspell compounds)
    ///     but stay ordinary wrong options: no child knows them, and they are the classic
    ///     misspellings of Zimmer, Fahrrad and Lied.
    /// </summary>
    public static readonly IReadOnlySet<string> NieAnbieten = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Baal", "Beehre", "Behr", "Hölle", "Rosse", "Sohne", "Sone", "Ur", "Wisse",
        "Beer", "Bone", "Jake", "Mel", "Moss", "Sanne", "Tigger", "Vane", "Water", "Wise"
    };

    /// <summary>Options shown, the right one included: 3 / 4 / 5 on level 1 / 2 / 3, plus up to 3 more with mastery (as in ABC-Sortieren).</summary>
    public static int Anzahl(int stufe, float mastery) => stufe + 2 + AbcSortieren.ZusatzFuer(mastery);

    public static IReadOnlyList<Teil> Zerlege(string muster)
    {
        var teile = new List<Teil>();
        var i = 0;
        while (i < muster.Length)
        {
            var zu = muster[i] switch { '[' => ']', '{' => '}', _ => (char?)null };
            if (zu is { } ende)
            {
                var j = muster.IndexOf(ende, i);
                teile.Add(new Teil(muster[(i + 1)..j], muster[i] == '[', muster[i] == '{'));
                i = j + 1;
            }
            else
            {
                var j = muster.IndexOfAny(['[', '{'], i);
                if (j < 0)
                    j = muster.Length;
                teile.Add(new Teil(muster[i..j], false, false));
                i = j;
            }
        }

        if (!teile.Any(t => t.Vokal))
            throw new ArgumentException($"'{muster}' has no vowel spot");
        return teile;
    }

    public static VokalArt ArtVon(string slot)
    {
        var s = slot.ToLowerInvariant();
        if (s.EndsWith("ck") || s.EndsWith("tz"))
            return VokalArt.CkTz;
        if (s.Length == 3 && s[1] == s[2] && !IstVokal(s[1]))
            return VokalArt.Doppelkonsonant;
        if (s.Contains('ä'))
            return VokalArt.Umlaut;
        if (s == "ie")
            return VokalArt.Ie;
        if (s.Length == 2 && s[1] == 'h')
            return VokalArt.DehnungsH;
        if (s.Length == 2 && s[0] == s[1])
            return VokalArt.Doppelvokal;
        if (s.Length == 1 && IstVokal(s[0]))
            return VokalArt.Ohne;
        throw new ArgumentException($"Unknown vowel slot '{slot}'");
    }

    private static bool IstVokal(char c) => "aeiouäöü".Contains(c);

    /// <summary>The ways to write a long vowel <paramref name="vokal" />: plain, with h, doubled (ie for i), doubled with h.</summary>
    private static IEnumerable<string> LangeZeichen(char vokal)
    {
        return vokal switch
        {
            'i' => ["i", "ih", "ie", "ieh"],
            'a' or 'e' or 'o' => [$"{vokal}", $"{vokal}h", $"{vokal}{vokal}", $"{vokal}{vokal}h"],
            'ä' => ["ä", "äh", "äe", "e", "eh", "ee"],
            _ => [$"{vokal}", $"{vokal}h", $"{vokal}e"]
        };
    }

    /// <summary>The consonant doubled the German way: k → ck, z → tz, others twice. Null if it is never doubled.</summary>
    private static string? Verdoppelt(char konsonant)
    {
        return konsonant switch
        {
            'k' => "ck",
            'z' => "tz",
            'h' or 'j' or 'w' or 'v' or 'x' or 'q' or 'ß' => null,
            _ when IstVokal(konsonant) => null,
            _ => $"{konsonant}{konsonant}"
        };
    }

    /// <summary>One way to write a spot; <see cref="Schluckt" />: it doubles the next letter, which then drops from the text after it.</summary>
    private sealed record Variante(string Text, string? Fehler, bool Schluckt = false);

    private static string WieOriginal(string original, string text) =>
        char.IsUpper(original[0]) ? char.ToUpperInvariant(text[0]) + text[1..] : text;

    private static IEnumerable<Variante> VokalVarianten(string slot, string danach)
    {
        var s = slot.ToLowerInvariant();
        var vokal = s[0];
        var art = ArtVon(slot);
        if (art is not (VokalArt.Doppelkonsonant or VokalArt.CkTz))
        {
            foreach (var zeichen in LangeZeichen(vokal))
                yield return new Variante(zeichen, zeichen == s ? null : vokal == 'ä' && zeichen[0] == 'e' ? "umlaut" : "zeichen");
            // Short: the next letter doubled when it stands alone before a vowel or at the end (Bünne, Zann).
            if (danach.Length > 0 && Verdoppelt(danach[0]) is { } doppelt &&
                (danach.Length == 1 || IstVokal(char.ToLowerInvariant(danach[1]))))
                yield return new Variante(vokal + doppelt, "laenge", true);
            yield break;
        }

        var konsonant = s[1..] switch
        {
            "ck" => "k",
            "tz" => "z",
            var cc => cc[..1]
        };
        foreach (var zeichen in LangeZeichen(vokal).Where(z => z[0] == vokal))
            yield return new Variante(zeichen + konsonant, "laenge");
        yield return new Variante(s, null);
        if (art == VokalArt.CkTz)
            yield return new Variante(vokal + konsonant + konsonant, "zeichen");
    }

    private static IEnumerable<Variante> KonsonantVarianten(string slot)
    {
        var s = slot.ToLowerInvariant();
        yield return new Variante(s, null);
        var andere = s switch
        {
            "d" => [("t", "auslaut")],
            "t" => [("d", "auslaut")],
            "b" => [("p", "auslaut")],
            "p" => [("b", "auslaut")],
            "g" => [("k", "auslaut")],
            "k" => [("g", "auslaut")],
            "f" => [("v", "fvw")],
            "v" => [("f", "fvw"), ("w", "fvw")],
            "w" => [("v", "fvw")],
            _ when s.Length == 2 && s[0] == s[1] => [(s[..1], "doppelt")],
            _ when s.Length == 1 => [(s + s, "doppelt")],
            _ => Array.Empty<(string, string)>()
        };
        foreach (var (text, fehler) in andere)
            yield return new Variante(text, fehler);
    }

    /// <summary>
    ///     Every spelling of <paramref name="wort" />: each combination of the ways to write its
    ///     spots, the right one included; other real words only <paramref name="mitRaetsel" />.
    /// </summary>
    public static IReadOnlyList<Schreibweise> Schreibweisen(VokalWort wort, bool mitRaetsel = false)
    {
        var ergebnisse = new List<Schreibweise>();
        Kombiniere(wort.Teile, 0, "", [], false, ergebnisse);
        return ergebnisse
            .OrderBy(s => s.Fehler.Count)
            .DistinctBy(s => s.Text)
            .Where(s => s.Text == wort.Wort || (!NieAnbieten.Contains(s.Text) && (mitRaetsel || !s.Echt)))
            .ToList();
    }

    private static void Kombiniere(IReadOnlyList<Teil> teile, int i, string text, List<string> fehler, bool geschluckt,
        List<Schreibweise> ergebnisse)
    {
        if (i == teile.Count)
        {
            ergebnisse.Add(new Schreibweise(text, [.. fehler]));
            return;
        }

        var teil = teile[i];
        if (!teil.Vokal && !teil.Konsonant)
        {
            Kombiniere(teile, i + 1, text + (geschluckt ? teil.Text[1..] : teil.Text), fehler, false, ergebnisse);
            return;
        }

        var danach = i + 1 < teile.Count && !teile[i + 1].Vokal && !teile[i + 1].Konsonant ? teile[i + 1].Text : "";
        var varianten = teil.Vokal ? VokalVarianten(teil.Text, danach) : KonsonantVarianten(teil.Text);
        foreach (var v in varianten)
        {
            if (v.Fehler is { } f)
                fehler.Add(f);
            Kombiniere(teile, i + 1, text + WieOriginal(teil.Text, v.Text), fehler, v.Schluckt, ergebnisse);
            if (v.Fehler is not null)
                fehler.RemoveAt(fehler.Count - 1);
        }
    }

    /// <summary>
    ///     How <paramref name="option" /> differs from <paramref name="wort" />'s right spelling:
    ///     "keine", "echt" (another real word, only with the riddle), or the kinds of
    ///     <see cref="Schreibweise.Fehler" /> joined in spot order ("zeichen", "fvw+zeichen+auslaut").
    /// </summary>
    public static string Fehlerart(VokalWort wort, string option)
    {
        if (option == wort.Wort)
            return "keine";
        var form = Schreibweisen(wort, mitRaetsel: true).First(s => s.Text == option);
        return form.Echt ? "echt" : form.Art;
    }

    private static List<Schreibweise> Falsche(VokalWort wort, bool mitRaetsel) =>
        [.. Schreibweisen(wort, mitRaetsel).Where(s => s.Text != wort.Wort)];

    private static List<Schreibweise> Pool(VokalWort wort, int stufe, bool mitRaetsel)
    {
        var falsche = Falsche(wort, mitRaetsel);
        return stufe switch
        {
            1 => [.. falsche.Where(s => s.Fehler.Count == 1)],
            2 => [.. falsche.Where(s => !s.Hoerbar && s.Fehler.Count <= 2)],
            _ => falsche
        };
    }

    /// <summary>
    ///     Words that make a task at <paramref name="stufe" />, with or without the riddle: enough
    ///     spellings for the level's options without mastery (<see cref="Anzahl" />). A word with
    ///     fewer only shows up on the lower levels it fills.
    /// </summary>
    public static IEnumerable<VokalWort> Woerter(int stufe, bool mitRaetsel)
    {
        return Alle.Where(w =>
        {
            var pool = Pool(w, stufe, mitRaetsel);
            // ck/tz waits for level 3.
            return pool.Count >= Anzahl(stufe, 0) - 1 && (stufe > 1 || w.Art != VokalArt.CkTz);
        });
    }

    /// <summary><paramref name="formen" /> reordered so that every kind of mistake comes once first, the rest after.</summary>
    private static IEnumerable<Schreibweise> Vielfalt(IEnumerable<Schreibweise> formen, Random rng)
    {
        var gemischt = formen.OrderBy(_ => rng.Next()).ToList();
        var erste = gemischt.DistinctBy(s => s.Art).ToList();
        return erste.Concat(gemischt.Except(erste));
    }

    private static IEnumerable<Schreibweise> Gemischt(List<Schreibweise> pool, int einzeln, Random rng)
    {
        var zuerst = Vielfalt(pool.Where(s => s.Fehler.Count == 1), rng).Take(einzeln).ToList();
        return zuerst.Concat(Vielfalt(pool.Except(zuerst), rng));
    }

    public static VokalAufgabe Generate(int stufe, float mastery, Random rng)
    {
        var mitRaetsel = rng.Next(2) == 0;
        var woerter = Woerter(stufe, mitRaetsel).ToList();
        var wort = woerter[rng.Next(woerter.Count)];
        var pool = Pool(wort, stufe, mitRaetsel);
        var falsch = Anzahl(stufe, mastery) - 1;
        IEnumerable<Schreibweise> reihenfolge = stufe switch
        {
            // One hearable spelling if the word has one (Kuh has none), then those of the same length, other hearable ones last.
            1 => Vielfalt(pool.Where(s => s.Hoerbar), rng).ToList() is var hoerbar
                ? hoerbar.Take(1).Concat(Vielfalt(pool.Where(s => !s.Hoerbar), rng)).Concat(hoerbar.Skip(1))
                : [],
            // One spot off first; two spots off only with more mastery.
            2 => Vielfalt(pool.Where(s => s.Fehler.Count == 1), rng)
                .Concat(Vielfalt(pool.Where(s => s.Fehler.Count == 2), rng)),
            // Half one spot off (the hard ones to tell apart), the rest any combination.
            _ => Gemischt(pool, (falsch + 1) / 2, rng)
        };
        var gewaehlt = reihenfolge.Select(s => s.Text).Distinct().Take(falsch).ToList();

        var optionen = gewaehlt.Append(wort.Wort).OrderBy(_ => rng.Next()).ToList();
        return new VokalAufgabe(wort.Wort, wort.Art, mitRaetsel ? wort.Hinweise : [], optionen,
            optionen.ToDictionary(o => o, o => Fehlerart(wort, o)));
    }
}
