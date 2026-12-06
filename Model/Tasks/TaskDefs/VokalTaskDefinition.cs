using Kidz2Learn.Model.Lesen;

namespace Kidz2Learn.Model.Tasks.TaskDefs;

/// <summary>"Wie schreibt man mich?": the generator gets the skill's mastery, which adds options.</summary>
public sealed class VokalTaskDefinition : BaseTaskDefinition
{
    public required Func<Random, float, VokalAufgabe> Generator { get; init; }

    internal override IChosenTask Choose(Random rng, Difficulty difficulty, ISkillMasteryStore store,
        int levelsAboveEasiest, float mastery)
    {
        return new LearningTask<VokalTaskDefinition>(this, Generator(rng, mastery), difficulty, store,
            levelsAboveEasiest);
    }
}
