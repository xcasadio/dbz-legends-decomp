using DbzLegendsGame.Battle;
using Xunit;

namespace DbzLegendsGame.Tests;

public class BattleMusicTests
{
    [Fact]
    public void The_eight_battle_sequences_are_drawn_and_no_other()
    {
        var random = new Random(1);

        int[] drawn = Enumerable.Range(0, 1000).Select(_ => new BattleMusic(BattleValues.Rules.Music, random).Sequence).ToArray();

        Assert.Equal(Enumerable.Range(8, 8), drawn.Distinct().Order());
        Assert.Equal(new BattleMusic(BattleValues.Rules.Music, new Random(5)).Sequence, new BattleMusic(BattleValues.Rules.Music, new Random(5)).Sequence);
    }

    [Theory]
    [InlineData(BattlePhase.Opening, 0.43f, 0)]
    [InlineData(BattlePhase.Entering, 1, 0.8f)]
    [InlineData(BattlePhase.Fighting, 1, 0.8f)]
    [InlineData(BattlePhase.KnockOut, 1, 0.8f)]
    [InlineData(BattlePhase.SuperAttack, 0, 2)]
    [InlineData(BattlePhase.Finished, 0, 0.8f)]
    public void Each_phase_has_its_level(BattlePhase phase, float volume, float seconds)
        => Assert.Equal(new MusicLevel(volume, seconds), new BattleMusic(BattleValues.Rules.Music, new Random(1)).LevelOf(phase));
}
