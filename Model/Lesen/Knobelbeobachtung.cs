using Kidz2Learn.Entities;
using Kidz2Learn.Model.Merkmale;

namespace Kidz2Learn.Model.Lesen;

/// <summary>The logged data of one answer to a <see cref="Knobelei" />: the whole story, so it can be checked offline.</summary>
public static class Knobelbeobachtung
{
    public static BeobachtungsDaten Fuer(Knobelei aufgabe, string antwort) => new(
        aufgabe.Richtig, antwort, aufgabe.Optionen,
        Lesezeit.Mindest([.. aufgabe.Saetze, aufgabe.Frage]),
        new Dictionary<string, string>
        {
            ["art"] = aufgabe.Art.ToString(),
            ["stufe"] = aufgabe.Stufe.ToString(),
            ["frageArt"] = aufgabe.FrageArt,
            ["text"] = string.Join(" ", aufgabe.Saetze),
            ["frage"] = aufgabe.Frage
        });
}
