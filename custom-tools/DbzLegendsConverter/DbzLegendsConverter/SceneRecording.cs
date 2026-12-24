namespace DbzLegendsConverter;

/// <summary>What a super attack scene shows and plays, one state per step of the game.</summary>
public sealed record SceneRecording(string Name, IReadOnlyList<SceneStep> Steps, IReadOnlyList<string> Warnings);

public sealed class SceneStep
{
    public required SceneCamera Camera { get; init; }

    /// <summary>By role; null for a role nobody plays.</summary>
    public required IReadOnlyList<SceneFighterState?> Fighters { get; init; }

    public List<SceneDraw> Draws { get; } = [];
    public List<SceneEffectState> Effects { get; } = [];

    /// <summary>The pictures of the effects of the battle, drawn after the rest.</summary>
    public List<SceneDraw> Sprites { get; } = [];
    public List<SceneSoundEvent> Sounds { get; } = [];
    public List<ScenePaletteRoll> PaletteRolls { get; } = [];
    public List<SceneTextureLoad> Textures { get; } = [];
    public List<SceneSpawn> Spawns { get; } = [];
}

/// <summary>The camera looks at <see cref="Target"/> from <see cref="Distance"/>; angles in 4096ths of a turn.</summary>
public readonly record struct SceneCamera(ScenePoint Angles, SceneVector Target, int Distance);

/// <param name="Sequence">The number of the picture sequence.</param>
/// <param name="DepthOffset">How far the picture is moved in the drawing order, or null for its own depth.</param>
public sealed record SceneFighterState(
    int Role, ScenePoint Position, ScenePoint Angles, int View, int Sequence, int Picture, int State, byte Red, byte Green, byte Blue,
    int DepthOffset);

/// <summary>Primitives drawn together: those of an entry of the scene file, or a part of them.</summary>
public sealed record SceneDraw(int Entry, int Group, int FirstPrimitive, IReadOnlyList<ScenePrimitive> Primitives);

/// <summary>One quad or triangle, ready to draw.</summary>
/// <param name="Placement">Where its corners go in the world; null when the scene writes its corners on the screen.</param>
/// <param name="Screen">The corners on the screen, or what is added to them after <paramref name="Placement"/>.</param>
/// <param name="Depth">Its place in the drawing order, 2047 for the back, or null when it comes from its distance.</param>
/// <param name="DepthOffset">What is added to the place its distance gives.</param>
public sealed record ScenePrimitive(
    int Kind, ScenePlacement? Placement, SceneCorners Vertices, SceneCorners Screen, uint Color0, uint Color1, uint Color2, uint Color3,
    ushort Uv0, ushort Uv1, ushort Uv2, ushort Uv3, ushort Clut, ushort TexturePage, bool SemiTransparent, bool RawTexture, int? Depth, int DepthOffset)
{
    /// <summary>One bit per corner of a primitive placed in the world that the scene still writes on the screen.</summary>
    public int FixedCorners { get; init; }
}

public readonly record struct SceneCorners(ScenePoint P0, ScenePoint P1, ScenePoint P2, ScenePoint P3);

/// <param name="FacesCamera">The rotation is relative to the camera.</param>
public sealed record ScenePlacement(ScenePoint Position, ScenePoint Angles, ScenePoint Scale, bool FacesCamera);

/// <param name="Id">Counts the effects of the scene, so that one can be followed from step to step.</param>
public readonly record struct SceneEffectState(int Id, int Number, ScenePoint Position, uint Group, int Frame);

public enum SceneSoundKind
{
    Scene,
    Battle,
    Cue,
    Volume,
    VoiceLoad,
    VoicePlay,
    CharacterVoice,
    CharacterVoicePlay,

    /// <summary>A shout of the animation of a fighter: the channel is its role.</summary>
    FighterVoice,
}

/// <param name="Channel">0 for any free channel.</param>
/// <param name="Sound">0 stops the channel.</param>
/// <param name="VolumeStep">For a volume: what is added per step up to <paramref name="VolumeEnd"/>; 0 sets it at once.</param>
public readonly record struct SceneSoundEvent(SceneSoundKind Kind, int Channel, int Sound, int Volume, int VolumeStep = 0, int VolumeEnd = 0);

/// <summary>Sixteen colours that a turning palette puts in the video memory.</summary>
public sealed record ScenePaletteRoll(int X, int Y, ushort[] Colors);

/// <summary>A picture or a palette that the scene puts in the video memory: 16-bit words, row by row.</summary>
public sealed record SceneTextureLoad(int X, int Y, int Width, int Height, ushort[] Words);

public enum SceneSpawnKind
{
    Afterimage,
    Projectile,
}

/// <param name="Role">The fighter it comes from, or -1.</param>
public readonly record struct SceneSpawn(SceneSpawnKind Kind, int Role, int Number, ScenePoint Position, ScenePoint Angles);
