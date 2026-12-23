namespace DbzLegendsGame.Battle.Contracts;

/// <summary>What a fighter can be asked to do, by a player or by the game. The attacks have the name of the input of a
/// player.</summary>
public enum FighterAction
{
    Stay,
    Forward,
    Back,
    Guard,
    Charge,
    Dash,
    Strike,

    /// <summary>Held to load the shot, it leaves when the action ends.</summary>
    Shoot,

    /// <summary>The attacks that throw the opponent.</summary>
    LaunchUp,
    LaunchDown,
    LaunchForward,

    /// <summary>The attacks that follow another one.</summary>
    RushForward,
    RushClockwise,
    RushCounterclockwise,

    /// <summary>Flies after the opponent a launch has thrown.</summary>
    Chase,

    /// <summary>Leaves a launch or a rush it receives.</summary>
    Escape,

    /// <summary>Calls a teammate while it is hit.</summary>
    CallAssist,
}
