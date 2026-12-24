namespace DbzLegendsGame.Battle;

/// <summary>Shows the scene of a super attack while the fight waits.</summary>
public interface ISuperSceneStage
{
    /// <summary>The scene is over and the picture is black: the result can be applied, and the fight goes on.</summary>
    event Action? Finished;

    /// <summary>Starts to show a scene. <see cref="Finished"/> always follows, even for a scene the project does not have.</summary>
    /// <param name="attacker">The seat of the one who attacks.</param>
    /// <param name="target">The seat of the one who is hit.</param>
    void Start(SuperScene scene, int attacker, int target);
}
