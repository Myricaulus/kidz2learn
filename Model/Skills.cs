using Kidz2Learn.Entities;
using Kidz2Learn.Shared.Extensions;
using Tavenem.Blazor.IndexedDB;

namespace Kidz2Learn.Model;

public static class Skill
{
    public const string ReadSyllables = "read_syllables";
    public const string ReadPrecise = "read_precise";
    public const string TurboRead = "read_turbo";
    public const string GraphemPhonem = "GraphemPhonem";
    public const string SilbenHammer = "silben_hammer";
    public const string ReadSentenceTruth = "read_sentence_truth";
    public const string ReadWhQuestion = "read_wh_question";
    public const string ReadRiddle = "read_riddle";
    public const string ReadNouns = "read_nouns";
    public const string ReadMirrorLetters = "read_mirror_letters";
    public const string ReadStoryMath = "read_story_math";
    public const string ReadAbcSort = "read_abc_sort";
    public const string ReadLogicStory = "read_logic_story";
    public const string ReadArticle = "read_article";
    public const string ReadVowelLength = "read_vowel_length";
    public const string ReadWordMemory = "read_word_memory";

    public static class Math
    {
        public const string Add15 = "add_1_5";
        public const string Add10NoCarry = "add_10_no_carry";
        public const string Add10WithCarry = "add_10_with_carry";
        public const string Sub10 = "sub_10";
        public const string Add20 = "add_20";
        public const string Sub20 = "sub_20";
        public const string Turbo10 = "turbo_10";
        public const string Turbo20 = "turbo_20";
    }
}

public sealed class SkillDefinition
{
    public required string Id { get; init; } // PK: skillId "add_1_5"
    public required string Domain { get; init; } // TaskDomain.Math, TaskDomain.Reading
    public required int Difficulty { get; init; } // Relative to other Domains
    public string? Category { get; init; } // "arithmetic", "geometry", "spelling"
    public required string DisplayName { get; init; } // "Addition bis 5"
}

/// <summary>
///     Domain tags, used exclusively via <see cref="SkillDefinition.Domain" /> - every registered
///     skill (in <see cref="SkillRegistry" />) carries one, and the domain-wide mixer pages
///     (DeutschMix.razor, MatheMix.razor) derive their <c>TaskHost</c> skill filter from
///     <see cref="SkillRegistry.ByDomain" />. A task or event definition's own subject is
///     therefore entirely transitive, through whichever skill id(s) it declares in
///     <see cref="Tasks.BaseTaskDefinition.Skills" /> - a definition type itself carries no domain
///     of its own. A task that trains skills from two different domains would, correctly, show up
///     in both domains' mixer pages under this scheme.
/// </summary>
public static class TaskDomain
{
    public const string Math = "math";
    public const string Reading = "reading";
}

public static class SkillRegistry
{
    private static readonly Dictionary<string, SkillDefinition> Skills = new()
    {
        {
            Skill.Math.Add15,
            new SkillDefinition
            {
                Id = Skill.Math.Add15, Domain = TaskDomain.Math, Category = "arithmetic", Difficulty = 1,
                DisplayName = "Addition bis 5"
            }
        },
        {
            Skill.Math.Add10NoCarry,
            new SkillDefinition
            {
                Id = Skill.Math.Add10NoCarry, Domain = TaskDomain.Math, Category = "arithmetic", Difficulty = 2,
                DisplayName = "Addition bis 10 ohne Übergang"
            }
        },
        {
            Skill.Math.Add10WithCarry,
            new SkillDefinition
            {
                Id = Skill.Math.Add10WithCarry, Domain = TaskDomain.Math, Category = "arithmetic", Difficulty = 3,
                DisplayName = "Addition mit Übergang"
            }
        },
        {
            Skill.Math.Add20,
            new SkillDefinition
            {
                Id = Skill.Math.Add20, Domain = TaskDomain.Math, Category = "arithmetic", Difficulty = 4,
                DisplayName = "Addition bis 20"
            }
        },
        {
            Skill.Math.Sub10,
            new SkillDefinition
            {
                Id = Skill.Math.Sub10, Domain = TaskDomain.Math, Category = "arithmetic", Difficulty = 3,
                DisplayName = "Subtraktion bis 10"
            }
        },
        {
            Skill.Math.Sub20,
            new SkillDefinition
            {
                Id = Skill.Math.Sub20, Domain = TaskDomain.Math, Category = "arithmetic", Difficulty = 4,
                DisplayName = "Subtraktion bis 20"
            }
        },
        {
            Skill.Math.Turbo10,
            new SkillDefinition
            {
                Id = Skill.Math.Turbo10, Domain = TaskDomain.Math, Category = "arithmetic", Difficulty = 4,
                DisplayName = "Turbo Rechnen bis 10"
            }
        },
        {
            Skill.ReadSyllables,
            new SkillDefinition
            {
                Id = Skill.ReadSyllables, Domain = TaskDomain.Reading, Category = "phonetics", Difficulty = 1,
                DisplayName = "Silben lesen"
            }
        },
        {
            Skill.ReadPrecise,
            new SkillDefinition
            {
                Id = Skill.ReadPrecise, Domain = TaskDomain.Reading, Category = "phonetics", Difficulty = 2,
                DisplayName = "Präzise lesen"
            }
        },
        {
            Skill.GraphemPhonem,
            new SkillDefinition
            {
                Id = Skill.GraphemPhonem, Domain = TaskDomain.Reading, Category = "phonetics", Difficulty = 2,
                DisplayName = "Buchstaben unterschiedlicher Aussprache"
            }
        },
        {
            Skill.SilbenHammer,
            new SkillDefinition
            {
                Id = Skill.SilbenHammer, Domain = TaskDomain.Reading, Category = "phonetics", Difficulty = 2,
                DisplayName = "Silbenhammer"
            }
        },
        {
            Skill.ReadSentenceTruth,
            new SkillDefinition
            {
                Id = Skill.ReadSentenceTruth, Domain = TaskDomain.Reading, Category = "comprehension", Difficulty = 2,
                DisplayName = "Quatsch-Detektor"
            }
        },
        {
            Skill.ReadWhQuestion,
            new SkillDefinition
            {
                Id = Skill.ReadWhQuestion, Domain = TaskDomain.Reading, Category = "comprehension", Difficulty = 3,
                DisplayName = "W-Fragen"
            }
        },
        {
            Skill.ReadRiddle,
            new SkillDefinition
            {
                Id = Skill.ReadRiddle, Domain = TaskDomain.Reading, Category = "comprehension", Difficulty = 2,
                DisplayName = "Wer bin ich?"
            }
        },
        {
            Skill.ReadNouns,
            new SkillDefinition
            {
                Id = Skill.ReadNouns, Domain = TaskDomain.Reading, Category = "grammar", Difficulty = 2,
                DisplayName = "Nomen finden"
            }
        },
        {
            Skill.ReadMirrorLetters,
            new SkillDefinition
            {
                Id = Skill.ReadMirrorLetters, Domain = TaskDomain.Reading, Category = "phonetics", Difficulty = 2,
                DisplayName = "Spiegelbuchstaben"
            }
        },
        {
            Skill.ReadAbcSort,
            new SkillDefinition
            {
                Id = Skill.ReadAbcSort, Domain = TaskDomain.Reading, Category = "spelling", Difficulty = 2,
                DisplayName = "ABC-Sortieren"
            }
        },
        {
            Skill.ReadLogicStory,
            new SkillDefinition
            {
                Id = Skill.ReadLogicStory, Domain = TaskDomain.Reading, Category = "comprehension", Difficulty = 3,
                DisplayName = "Knobelgeschichten"
            }
        },
        {
            Skill.TurboRead,
            new SkillDefinition
            {
                Id = Skill.TurboRead, Domain = TaskDomain.Reading, Category = "fluency", Difficulty = 3,
                DisplayName = "Turbo-Lesen"
            }
        },
        {
            Skill.ReadArticle,
            new SkillDefinition
            {
                Id = Skill.ReadArticle, Domain = TaskDomain.Reading, Category = "grammar", Difficulty = 3,
                DisplayName = "Artikel-Turbo"
            }
        },
        {
            Skill.ReadVowelLength,
            new SkillDefinition
            {
                Id = Skill.ReadVowelLength, Domain = TaskDomain.Reading, Category = "spelling", Difficulty = 2,
                DisplayName = "Wie schreibt man mich?"
            }
        },
        {
            Skill.ReadWordMemory,
            new SkillDefinition
            {
                Id = Skill.ReadWordMemory, Domain = TaskDomain.Reading, Category = "phonetics", Difficulty = 2,
                DisplayName = "Wörter-Memory"
            }
        },
        {
            Skill.ReadStoryMath,
            new SkillDefinition
            {
                Id = Skill.ReadStoryMath, Domain = TaskDomain.Math, Category = "word_problems", Difficulty = 3,
                DisplayName = "Textaufgaben"
            }
        }
    };

    public static IReadOnlyDictionary<string, SkillDefinition> All => Skills;

    public static SkillDefinition Get(string id)
    {
        return Skills.TryGetValue(id, out var v)
            ? v
            : new SkillDefinition { Id = id, Domain = "unkown", Difficulty = 1, DisplayName = "unknown" };
    }

    public static IEnumerable<SkillDefinition> ByDomain(string domain)
    {
        return Skills.Values.Where(s => s.Domain == domain);
    }

    public static IEnumerable<SkillDefinition> ByCategory(string category)
    {
        return Skills.Values.Where(s => s.Category == category);
    }
}

public record SkillView(SkillDefinition Definition, SkillState State);

/// <summary>A skill's mastery right before and after one attempt was scored.</summary>
public sealed record MasteryChange(float Before, float After);

/// <summary>
///     Storage boundary for skill mastery. Extracted so <see cref="AdaptiveTaskGenerator" /> can be
///     unit-tested with a fake store instead of a real IndexedDB/JSInterop-backed one.
/// </summary>
public interface ISkillMasteryStore
{
    /// <param name="weight">Share of the full mastery change this skill gets (<see cref="Tasks.BaseTaskDefinition.WeightOf" />).</param>
    Task<MasteryChange> Adjust(string skillId, Difficulty difficulty, int timeMs, Kompetenzniveau specificTaskHistory,
        bool success, float weight);

    Task<IEnumerable<SkillView>> GetSkillViewEnumerableAsync();
}

/// <summary>
///     Two mastery profiles: solo (<c>SkillStates</c>) and Koop (<c>SkillStatesKoop</c>, two kids
///     playing together). A solo answer adjusts both, a Koop answer only the Koop one, and the
///     picker reads the profile of the current <see cref="PlayMode" />. A skill Koop hasn't seen yet
///     starts as a copy of its solo state.
/// </summary>
public sealed class SkillMasteryStore(IndexedDb skillDb) : ISkillMasteryStore
{
    private readonly IndexedDbStore _solo = skillDb["SkillStates"]
                                            ?? throw new InvalidOperationException("SkillStates DB failed to init");

    private readonly IndexedDbStore _koop = skillDb["SkillStatesKoop"]
                                            ?? throw new InvalidOperationException("SkillStatesKoop DB failed to init");

    public async Task<MasteryChange> Adjust(string skillId, Difficulty difficulty, int timeMs,
        Kompetenzniveau specificTaskHistory, bool success, float weight)
    {
        var solo = await _solo.GetItemAsync<SkillState>(skillId);
        var koop = await _koop.GetItemAsync<SkillState>(skillId);
        if (PlayMode.Koop)
            return await AdjustIn(_koop, koop ?? solo ?? NewState(skillId), difficulty, timeMs, specificTaskHistory,
                success, weight);

        var change = await AdjustIn(_solo, solo ?? NewState(skillId), difficulty, timeMs, specificTaskHistory, success,
            weight);
        if (koop is not null)
            await AdjustIn(_koop, koop, difficulty, timeMs, specificTaskHistory, success, weight);
        return change;
    }

    private static SkillState NewState(string skillId) => new()
        { Id = skillId, EffectiveDifficulty = SkillRegistry.All[skillId].Difficulty };

    private static async Task<MasteryChange> AdjustIn(IndexedDbStore store, SkillState s, Difficulty difficulty,
        int timeMs, Kompetenzniveau specificTaskHistory, bool success, float weight)
    {
        float delta;
        if (success)
            delta = difficulty switch
            {
                Difficulty.Normal => 0.03f,
                Difficulty.Hard => 0.06f,
                Difficulty.Extreme => 0.1f,
                _ => 0.03f
            };
        else
            delta = difficulty switch
            {
                Difficulty.Normal => -0.05f,
                Difficulty.Hard => -0.02f,
                Difficulty.Extreme => -0.01f,
                _ => -0.05f
            };
        s.Attempts++;
        if (success)
        {
            s.Success++;
            s.SuccessRow++;
            s.SuccessFail = 0;
        }
        else
        {
            s.SuccessRow = 0;
            s.SuccessFail++;
        }

        s.AttemptsHistory.Add(new SkillAttempt
        {
            Correct = success,
            EffectiveDifficulty = s.EffectiveDifficulty,
            NeededTimeMs = timeMs,
            FailReason = AttemptFailReason.Unknown // TODO: try to guess AttemptFailReason
        });

        // specificTaskHistory contains the history of last 20 attempts about this specific Task, like "5+6" or "5+7"
        specificTaskHistory.CountFalsch(); // return how many of the last 20 were failed
        specificTaskHistory.CountRichtig(); // return how many of the last 20 were successful
        specificTaskHistory
            .CountLastFalschRow(); // return 0 if last attempt was a success, otherwise how many of the last attempts were wrong in a row
        specificTaskHistory
            .CountLastRichtigRow(); // return 0 if last attempt has failed, otherwise how many of the last attempts were correct in a row

        float SkillRowFactor(SkillState s)
        {
            if (s.SuccessRow > 0)
                return 1f + 0.15f * (float)Math.Log2(1 + s.SuccessRow);

            if (s.SuccessFail > 0)
                return 1f / (1f + 0.2f * s.SuccessFail);

            return 1f;
        }

        float TaskRowFactor(Kompetenzniveau taskHistory)
        {
            var good = taskHistory.CountLastRichtigRow();
            var bad = taskHistory.CountLastFalschRow();

            if (good > 0)
                return 1f + 0.2f * (float)Math.Sqrt(good);

            if (bad > 0)
                return 1f / (1f + 0.3f * bad);

            return 1f;
        }

        float TimeFactor(int timeMs, float effectiveDifficulty)
        {
            // Erwartete Zeit steigt mit Schwierigkeit
            var expectedMs = 1500f + effectiveDifficulty * 2000f;

            var ratio = expectedMs / Math.Max(timeMs, 5000);

            return Math.Clamp(ratio, 0.5f, 1.8f);
        }
        // TODO: Compute new "effectiveDifficulty" dependend on past perfomance, to adjust probabilty of showing tasks for this skill in future. 
        // higher difficulty => less probability. This should mainly reduce frustration.

        // TODO: Compute Mastery Delta dependend on past perfomance, utilizing Bayesian Knowledge Tracing. 
        // This is the main key value for selecting a fitting Task for this or following skills


        var finaldelta = weight *
                         delta *
                         SkillRowFactor(s) *
                         TaskRowFactor(specificTaskHistory) *
                         TimeFactor(timeMs, s.EffectiveDifficulty);
        var before = s.Mastery;
        s.LastAttempt = DateTime.Now;
        s.Mastery = Math.Clamp(s.Mastery + finaldelta, 0, 1);
        Console.WriteLine($"{store.StoreName}|{s.Id}|A:{s.Attempts}|S:{s.Success}|M:{s.Mastery}|Δ:{delta}");
        await store.StoreItemAsync(s);
        return new MasteryChange(before, s.Mastery);
    }

    private async Task<IReadOnlyDictionary<string, SkillState>> Snapshot()
    {
        var solo = await _solo.ToDictionaryAsync<SkillState>();
        if (!PlayMode.Koop)
            return solo;
        var koop = await _koop.ToDictionaryAsync<SkillState>();
        return solo.Keys.Union(koop.Keys).ToDictionary(id => id, id => koop.GetValueOrDefault(id) ?? solo[id]);
    }

    public async Task<IEnumerable<SkillView>> GetSkillViewEnumerableAsync()
    {
        // Alle SkillStates aus der DB holen
        var statesById = await Snapshot();

        // Alle Skills in SkillRegistry einbeziehen
        return SkillRegistry.All.Values
            .Select(def => new SkillView(def, statesById.GetValueOrDefault(def.Id) ?? new SkillState { Id = def.Id }));
    }
}

/// <summary>
///     Reads mastery like the store it wraps but never changes it: answers given while a debug
///     override forces tasks (<see cref="AdaptiveTaskGenerator.DebugOverride" />) leave the
///     learner's mastery alone.
/// </summary>
public sealed class NurLesenderMasteryStore(ISkillMasteryStore inner) : ISkillMasteryStore
{
    /// <summary>The store to pick and score tasks with: read-only while a debug override is active.</summary>
    public static ISkillMasteryStore FuerAufgaben(IndexedDb db)
    {
        var store = new SkillMasteryStore(db);
        return AdaptiveTaskGenerator.DebugOverride is null ? store : new NurLesenderMasteryStore(store);
    }

    public async Task<MasteryChange> Adjust(string skillId, Difficulty difficulty, int timeMs,
        Kompetenzniveau specificTaskHistory, bool success, float weight)
    {
        var mastery = (await inner.GetSkillViewEnumerableAsync())
            .FirstOrDefault(v => v.State.Id == skillId)?.State.Mastery ?? 0f;
        return new MasteryChange(mastery, mastery);
    }

    public Task<IEnumerable<SkillView>> GetSkillViewEnumerableAsync() => inner.GetSkillViewEnumerableAsync();
}
