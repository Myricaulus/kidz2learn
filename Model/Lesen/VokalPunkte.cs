using Kidz2Learn.Entities;
using Kidz2Learn.Model.Merkmale;

namespace Kidz2Learn.Model.Lesen;

/// <summary>
///     Points for "Wie schreibt man mich?": <see cref="ProOption" /> per spelling to compare, plus
///     the riddle's words at <see cref="RaetselFaktor" /> when it is shown. Like
///     <see cref="RaetselPunkte" />, a word the child already spells reliably pays less (down to
///     <see cref="RaetselPunkte.MinBekanntFaktor" /> at 100 % of its last attempts right), and a
///     wrong pick before the right one halves the points.
/// </summary>
public static class VokalPunkte
{
    public const double ProOption = 0.75;
    public const double RaetselFaktor = 0.5;
    public const int Min = 1;

    public static int Berechne(VokalAufgabe aufgabe, double anteilRichtig, bool mitFehlgriff)
    {
        var punkte = aufgabe.Optionen.Count * ProOption;
        if (aufgabe.MitRaetsel)
            punkte += LesePunkte.ForText([.. aufgabe.Hinweise]) * RaetselFaktor;
        punkte *= 1 - (1 - RaetselPunkte.MinBekanntFaktor) * Math.Clamp(anteilRichtig, 0, 1);
        if (mitFehlgriff)
            punkte /= 2;
        return Math.Max(Min, (int)Math.Round(punkte, MidpointRounding.AwayFromZero));
    }
}

/// <summary>
///     The logged data of one pick in "Wie schreibt man mich?". <c>fehlerart</c> tells a wrong
///     vowel length (can be heard) from a wrong length mark (word image only), see
///     <see cref="Vokallaenge.Fehlerart" />; <c>fehlerarten</c> lists it for every option.
/// </summary>
public static class VokalBeobachtung
{
    /// <param name="tonDa">The word has a recording, so without the riddle it was played to the child.</param>
    public static BeobachtungsDaten Fuer(VokalAufgabe aufgabe, string antwort, bool tonDa) => new(
        aufgabe.Richtig, antwort, aufgabe.Optionen,
        Lesezeit.Mindest([.. aufgabe.Hinweise, .. aufgabe.Optionen]),
        new Dictionary<string, string>
        {
            ["art"] = aufgabe.Art.ToString(),
            ["modus"] = aufgabe.MitRaetsel ? "raetsel" : "ohne",
            ["ton"] = tonDa ? "ja" : "nein",
            ["fehlerart"] = aufgabe.Fehlerarten[antwort],
            ["fehlerarten"] = string.Join(",", aufgabe.Optionen.Select(o => $"{o}={aufgabe.Fehlerarten[o]}"))
        });
}
