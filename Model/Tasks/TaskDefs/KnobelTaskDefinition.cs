using Kidz2Learn.Model.Lesen;

namespace Kidz2Learn.Model.Tasks.TaskDefs;

public sealed class KnobelTaskDefinition : BaseTaskDefinition
{
    public required Func<Random, Knobelei> Generator { get; init; }

    internal override IChosenTask Choose(Random rng, Difficulty difficulty, ISkillMasteryStore store,
        int levelsAboveEasiest, float mastery)
    {
        return new LearningTask<KnobelTaskDefinition>(this, Generator(rng), difficulty, store,
            levelsAboveEasiest);
    }
}
