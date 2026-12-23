namespace DbzLegendsConverter;

/// <summary>The opening shot of a battle, in CasaEngine units: a camera that turns around the middle of the arena.</summary>
public static class BattleArenaCamera
{
    /// <summary>The focus, above the middle of the arena.</summary>
    public static float FocusHeight(VsExeConstants constants) => constants.CameraTargetHeight;

    /// <summary>Horizontal distance from the focus to the eye.</summary>
    public static float Radius(VsExeConstants constants) => (float)(constants.CameraDistance * Math.Cos(Pitch(constants)));

    /// <summary>Height of the eye above the focus.</summary>
    public static float HeightAboveFocus(VsExeConstants constants) => (float)(constants.CameraDistance * Math.Sin(Pitch(constants)));

    public static float EyeHeight(VsExeConstants constants) => FocusHeight(constants) + HeightAboveFocus(constants);

    /// <summary>Downward tilt, in radians.</summary>
    public static double Pitch(VsExeConstants constants) => constants.CameraPitch * Math.Tau / VsExeConstants.AngleUnitsPerTurn;
}
