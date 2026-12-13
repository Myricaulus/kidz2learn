using Kidz2Learn.Model.Lesen;
using Kidz2Learn.Model.Tasks.TaskDefs;

namespace Kidz2Learn.Model.Tasks;

/// <summary>
///     Sentence-level reading comprehension ("Lesedetektiv"): judging whether a sentence makes
///     sense, answering W-questions about a single sentence, "Wer bin ich?" riddles, generated logic stories
///     ("Knobelgeschichten"), and search
///     grids (nouns among words, one mirror letter among b/d/p/q), putting words in ABC order and picking the
///     right spelling of a long or short vowel ("Wie schreibt man mich?"), and the Wörter-Memory of
///     look-alike nonsense words. Content lives in
///     <see cref="QuatschSaetze" /> / <see cref="WFragen" /> / <see cref="RaetselSammlung" /> /
///     <see cref="Knobelgeschichten" /> /
///     <see cref="NomenSammlung" /> / <see cref="Spiegelbuchstaben" /> / <see cref="AbcSortieren" /> /
///     <see cref="Vokallaenge" /> / <see cref="WortMemory" />.
/// </summary>
public static class LeseVerstehenTaskRegistry
{
    private static readonly List<QuatschTaskDefinition> QuatschDefs =
    [
        new()
        {
            Skills = [Skill.ReadSentenceTruth],
            DifficultyLevel = 1,
            View = "quatsch-detektor",
            Generator = QuatschSaetze.GenerateLeicht
        },
        new()
        {
            Skills = [Skill.ReadSentenceTruth],
            DifficultyLevel = 2,
            View = "quatsch-detektor",
            Generator = QuatschSaetze.GenerateSchwer
        }
    ];

    private static readonly List<WFrageTaskDefinition> WFrageDefs =
    [
        new()
        {
            Skills = [Skill.ReadWhQuestion],
            DifficultyLevel = 1,
            View = "w-frage",
            Generator = WFragen.GenerateLeicht
        },
        new()
        {
            Skills = [Skill.ReadWhQuestion],
            DifficultyLevel = 2,
            View = "w-frage",
            Generator = WFragen.GenerateSchwer
        },
        Rechnen(Rechenart.Plus, 2, Rechengeschichten.GenerateRechnenLeicht),
        Rechnen(Rechenart.Minus, 2, Rechengeschichten.GenerateRechnenLeicht),
        Rechnen(Rechenart.Plus, 3, Rechengeschichten.GenerateRechnen),
        Rechnen(Rechenart.Minus, 3, Rechengeschichten.GenerateRechnen),
        new()
        {
            Skills = [Skill.ReadStoryMath, Skill.ReadWhQuestion],
            SkillWeights = new Dictionary<string, float> { [Skill.ReadWhQuestion] = 0.5f },
            DifficultyLevel = 2,
            View = "w-frage",
            Generator = Rechengeschichten.GenerateAblesen
        }
    ];

    /// <summary>
    ///     A word problem to calculate trains <see cref="Skill.ReadStoryMath" /> fully, and reading the
    ///     question and the arithmetic along the way at half weight each.
    /// </summary>
    private static WFrageTaskDefinition Rechnen(Rechenart art, int level, Func<Rechenart, Random, WFrageSerie> generate)
    {
        var rechnen = art == Rechenart.Plus ? Skill.Math.Add10NoCarry : Skill.Math.Sub10;
        return new WFrageTaskDefinition
        {
            Skills = [Skill.ReadStoryMath, Skill.ReadWhQuestion, rechnen],
            SkillWeights = new Dictionary<string, float> { [Skill.ReadWhQuestion] = 0.5f, [rechnen] = 0.5f },
            DifficultyLevel = level,
            View = "w-frage",
            Generator = rng => generate(art, rng)
        };
    }

    private static readonly List<RaetselTaskDefinition> RaetselDefs =
    [
        new()
        {
            Skills = [Skill.ReadRiddle],
            DifficultyLevel = 1,
            View = "raetsel",
            Generator = RaetselSammlung.GenerateLeicht
        },
        new()
        {
            Skills = [Skill.ReadRiddle],
            DifficultyLevel = 2,
            View = "raetsel",
            Generator = RaetselSammlung.GenerateSchwer
        }
    ];

    private static readonly List<SuchRasterTaskDefinition> SuchRasterDefs =
    [
        .. from groesse in Enum.GetValues<NomenRaster.Groesse>()
            from art in Enum.GetValues<NomenRaster.WortArt>()
            select new SuchRasterTaskDefinition
            {
                Skills = [Skill.ReadNouns],
                DifficultyLevel = NomenRaster.Stufe(groesse, art),
                View = "such-raster",
                Generator = rng => NomenSammlung.Generate(groesse, art, rng)
            },
        new()
        {
            Skills = [Skill.ReadMirrorLetters],
            DifficultyLevel = 2,
            FuerLeseprofil = true,
            View = "such-raster",
            Generator = Spiegelbuchstaben.GenerateMittel
        },
        new()
        {
            Skills = [Skill.ReadMirrorLetters],
            DifficultyLevel = 3,
            FuerLeseprofil = true,
            View = "such-raster",
            Generator = Spiegelbuchstaben.GenerateSchwer
        }
    ];

    private static readonly List<AbcSortierTaskDefinition> AbcDefs =
    [
        .. from stufe in new[] { 1, 2, 3 }
            select new AbcSortierTaskDefinition
            {
                Skills = [Skill.ReadAbcSort],
                DifficultyLevel = stufe,
                View = "abc-sortieren",
                Generator = (rng, mastery) => AbcSortieren.Generate(stufe, mastery, rng)
            }
    ];

    private static readonly List<KnobelTaskDefinition> KnobelDefs =
    [
        .. from art in Enum.GetValues<KnobelArt>()
            from stufe in Enumerable.Range(1, Knobelgeschichten.Stufen)
            select new KnobelTaskDefinition
            {
                Skills = [Skill.ReadLogicStory],
                DifficultyLevel = stufe,
                View = "knobelei",
                Generator = rng => Knobelgeschichten.Generate(art, stufe, rng)
            }
    ];

    private static readonly List<VokalTaskDefinition> VokalDefs =
    [
        .. from stufe in Enumerable.Range(1, Vokallaenge.Stufen)
            select new VokalTaskDefinition
            {
                Skills = [Skill.ReadVowelLength],
                DifficultyLevel = stufe,
                View = "vokal",
                Generator = (rng, mastery) => Vokallaenge.Generate(stufe, mastery, rng)
            }
    ];

    private static readonly List<WortMemoryTaskDefinition> WortMemoryDefs =
    [
        .. from stufe in Enumerable.Range(1, WortMemory.Stufen)
            select new WortMemoryTaskDefinition
            {
                Skills = [Skill.ReadWordMemory],
                DifficultyLevel = stufe,
                FesteDauer = true,
                View = "wort-memory",
                Generator = (rng, mastery) => WortMemory.Generate(stufe, mastery, rng)
            }
    ];

    public static IReadOnlyList<KnobelTaskDefinition> Knobel => KnobelDefs;
    public static IReadOnlyList<WortMemoryTaskDefinition> Memory => WortMemoryDefs;
    public static IReadOnlyList<VokalTaskDefinition> Vokal => VokalDefs;
    public static IReadOnlyList<QuatschTaskDefinition> Quatsch => QuatschDefs;
    public static IReadOnlyList<WFrageTaskDefinition> WFrage => WFrageDefs;
    public static IReadOnlyList<RaetselTaskDefinition> Raetsel => RaetselDefs;
    public static IReadOnlyList<SuchRasterTaskDefinition> SuchRaster => SuchRasterDefs;
    public static IReadOnlyList<AbcSortierTaskDefinition> Abc => AbcDefs;
}
