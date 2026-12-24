using CasaEngine.Framework.Scene.Entities.Components;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Xunit;

namespace DbzLegendsGame.Tests;

public sealed class ArenaScriptTests
{
    private static readonly BattleStageSettings Settings = new()
    {
        BackdropDistance = 2385, BackdropPairsPerTurn = 8, GroundPictureSize = 512, EntranceSeconds = 4, StartHealth = 1600,
    };

    // A ground that moved by less than a picture would slide under the fighters.
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(200, -250, 0, 0)]
    [InlineData(300, -300, 512, -512)]
    [InlineData(-3900, 3600, -4096, 3584)]
    public void The_ground_follows_the_camera_by_whole_pictures(float x, float z, float expectedX, float expectedZ)
    {
        var camera = new PerspectiveCameraComponent { LocalPosition = new Vector3(x, 700, z) };

        Assert.Equal(new Vector3(expectedX, 0, expectedZ), ArenaScript.GroundPlace(camera, Settings));
    }
}
