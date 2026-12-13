using Kidz2Learn.Model.Lesen;

namespace Kidz2Learn.Model.Tasks.TaskDefs;

/// <summary>"Wörter-Memory": the generator gets the skill's mastery, which adds pairs and tightens the turn target.</summary>
public sealed class WortMemoryTaskDefinition : BaseTaskDefinition
{
    public required Func<Random, float, WortMemoryAufgabe> Generator { get; init; }

    internal override IChosenTask Choose(Random rng, Difficulty difficulty, ISkillMasteryStore store,
        int levelsAboveEasiest, float mastery)
    {
        return new LearningTask<WortMemoryTaskDefinition>(this, Generator(rng, mastery), difficulty, store,
            levelsAboveEasiest);
    }
}
