using PsxTools;

namespace DbzLegendsConverter;

/// <summary>A fighter of a scene: its character number and its archive.</summary>
public sealed record SceneActor(int Character, byte[] Archive);

/// <summary>Who plays a scene. The teammates move up when one is missing.</summary>
public sealed record SceneCast(SceneActor Attacker, SceneActor Target, IReadOnlyList<SceneActor> AttackerTeammates, IReadOnlyList<SceneActor> TargetTeammates);

/// <summary>A command that asks whether a voice line is ready, and the bits it then sets in a variable.</summary>
public readonly record struct SceneVoicePoll(SceneVoiceWait Wait, int Voice, int Variable, int Bits);

public enum SceneVoiceWait
{
    Loaded,
    Finished,
    CharacterFinished,
}

/// <summary>
/// Plays a super attack scene step by step without drawing it, and records what it shows. Its commands are those of the
/// table 0x800822F4 of VS.EXE, run by ExecuteAnimStreamBatch @ 0x80036768. All the state is kept at the game's addresses.
/// </summary>
public sealed partial class SceneEvaluator : ISceneStreamHost
{
    private const int RoleCount = 6, TargetRole = 3, StreamCount = 16, EntryCount = 64;
    private const uint SceneFile = 0x801D2000, Relocation = SceneFile - ChBinLoader.CompileTimeBase;

    // The working memory of the commands, cleared at the start of a scene.
    private const uint
        Work = 0x801F2000, Rotations = Work, Positions = Work + 0x80, Scales = Work + 0x100, Vertices = Work + 0x180,
        Polygons = Work + 0x5180, Depths = Work + 0x8580, LengthAdded = Work + 0x8780, LengthMaximum = Work + 0x8800,
        Entries = Work + 0x8880, EntrySizes = Work + 0x8980, Streams = Work + 0x8A00, Countdowns = Work + 0x8A40,
        Variables = Work + 0x8A64, Move = Work + 0x8A84, EffectSlots = Work + 0x8AAC, StateWaits = Work + 0x8B0C,
        StateMasks = Work + 0x8B24, PictureSlots = Work + 0x8B30, PictureStarts = Work + 0x8B70, PictureCurrents = Work + 0x8BB0,
        PictureDelays = Work + 0x8BF0, PicturePlaces = Work + 0x8C00;

    public const int WorkSize = 0x8C48;
    private const uint VertexStride = 0x20, PolygonStride = 0x34;

    // The camera of the scratchpad: the one the commands set, and the one on screen, copied at the start of a frame.
    private const uint Scratchpad = 0x1F800000, ShownAngles = Scratchpad + 0x7C, ShownTarget = Scratchpad + 0xB4, ShownDistance = Scratchpad + 0xC0,
        CameraAngles = Scratchpad + 0x84, CameraTarget = Scratchpad + 0xC4, CameraDistance = Scratchpad + 0xD0;

    private const uint PaletteRequests = 0x80099090, FixedPaletteRequests = 0x800990C0, FixedPalettes = 0x800826E0;
    private const int PaletteRequestSize = 0xC;
    private const uint EffectTable = 0x800217F0, CharacterRows = 0x80082ED4;

    // Zones of our own, away from those of the game.
    private const uint Archives = 0x80400000, ArchiveStride = 0x100000, Fighters = 0x80300000, FighterStride = 0x1000,
        TaskHeader = 0x18, Tasks = 0x80310000, SpawnedTasks = Tasks + 0x20000;

    // A role nobody plays has the address 0: the commands then write to the start of the memory, which nothing shows.
    private const int AbsentFighterSize = 0x240;

    private const uint
        FighterPictures = 0x80, FighterTargetTask = 0xAC, FighterMinimum = 0xB0, FighterMaximum = 0xB8, FighterNode = 0xF8, FighterPosition = 0x114, FighterAngles = 0x11C,
        FighterFlags = 0x134, FighterDepth = 0x140, FighterFile = 0x144, FighterTables = 0x148, FighterTint = 0x150, FighterHold = 0x162,
        FighterState = 0x16A;

    /// <summary>Where a scene starts: the attacker and the camera, then the target.</summary>
    private static readonly ScenePoint AttackerStart = new(-20000, 0, -26383), TargetStart = new(-26383, 0, -26383);

    private readonly SceneMemory _memory = new();
    private readonly SceneMath _math;
    private readonly SceneHitTest _hits;
    private readonly SceneStreams _streams;
    private readonly byte[] _work;
    private readonly byte[] _scratchpad;
    private readonly string _name;
    private readonly byte[] _file;
    private readonly Dictionary<int, SceneCommand> _commands = [];
    private readonly CameraMove _camera = new();
    private readonly uint[] _roles = new uint[RoleCount];
    private readonly int[] _characters = new int[RoleCount];
    private readonly List<SceneTask> _tasks = [];
    private readonly List<string> _warnings = [];
    private uint _nextTask = Tasks, _nextSpawnedTask = SpawnedTasks, _random, _projectileHit;
    private int _nextTaskId;
    private SceneStep _step;

    private enum TaskKind
    {
        /// <summary>An effect of a command.</summary>
        Effect,
        Projectile,

        /// <summary>An effect that the animation of a fighter starts.</summary>
        Spawned,
    }

    /// <summary>The game updates its effects and its projectiles after the commands, in the order they were created.</summary>
    private sealed record SceneTask(uint Address, int Id, int Number, TaskKind Kind)
    {
        /// <summary>What is added to the scale of the parts of the picture.</summary>
        public (int X, int Y) Scale { get; init; } = (0x200, 0x200);

        public int Nearer { get; init; }

        /// <summary>The picture depends on the side the camera sees.</summary>
        public bool HasViews { get; init; }

        /// <summary>The effect goes on while the byte there has this value; 0 for one that ends by itself.</summary>
        public (uint Address, byte Value) Holder { get; init; }
    }

    public SceneEvaluator(PsxExecutable executable, byte[] sceneFile, string name, SceneCast cast, uint seed = 0)
    {
        ArgumentNullException.ThrowIfNull(cast);
        _name = name;
        _file = sceneFile;
        _random = seed;
        _math = new SceneMath(executable);
        _memory.Map(executable.File.TextAddress, executable.File.Read(executable.File.TextAddress, (int)executable.File.TextSize, "VS.EXE").ToArray());
        _memory.Map(0, new byte[AbsentFighterSize]);
        _work = _memory.Map(Work, new byte[WorkSize]);
        _scratchpad = _memory.Map(Scratchpad, new byte[0x400]);
        _memory.Map(Fighters, new byte[FighterStride * RoleCount]);
        _memory.Map(Tasks, new byte[0x40000]);
        _memory.Map(SceneFile, (byte[])sceneFile.Clone());
        _hits = new SceneHitTest(_memory, _math);
        _streams = new SceneStreams(_memory, _math, _hits, this);
        RelocateHeader();
        ReadEntries();
        PlaceFighters(cast);
        PlaceCamera();

        // The fighters are updated once more than the commands: the frame that loads the scene updates them too.
        _step = new SceneStep { Camera = ReadCamera(), Fighters = new SceneFighterState?[RoleCount] };
        UpdateFighters();
    }

    /// <summary>How many steps a voice line lasts. By default a line ends at once.</summary>
    public Func<int, int> VoiceSteps { get; set; } = static _ => 0;

    /// <summary>Answers whether a voice line is loaded or over at this step, instead of the lines of the scene.</summary>
    public Func<SceneVoicePoll, bool>? IsVoiceReady { get; set; }

    /// <summary>The state of the commands, as in the memory of the game.</summary>
    public ReadOnlySpan<byte> WorkMemory => _work;

    public ReadOnlySpan<byte> ScratchpadMemory => _scratchpad;
    public uint Seed => _random;
    public bool IsOver { get; private set; }
    public int StepCount { get; private set; }
    public IReadOnlyList<string> Warnings => _warnings;

    /// <summary>The record of a fighter, 0x240 bytes; empty for a role nobody plays.</summary>
    public byte[] ReadFighter(int role)
    {
        if (_roles[role] == 0)
            return [];
        var bytes = new byte[AbsentFighterSize];
        for (uint i = 0; i < bytes.Length; i++)
            bytes[i] = _memory.ReadU8(_roles[role] + i);
        return bytes;
    }

    /// <exception cref="InvalidDataException">The scene does something the evaluator does not know, or has no end.</exception>
    public SceneRecording Run(int maximumSteps = 5000)
    {
        var steps = new List<SceneStep>();
        while (!IsOver)
        {
            if (steps.Count == maximumSteps)
                throw new InvalidDataException($"'{_name}' is not over after {maximumSteps} steps.");
            steps.Add(Step());
        }

        return new SceneRecording(_name, steps, _warnings);
    }

    /// <summary>One step of the game: the camera, the fighters, the commands, then the effects.</summary>
    public SceneStep Step()
    {
        ShowCamera();
        _step = new SceneStep { Camera = ReadCamera(), Fighters = new SceneFighterState?[RoleCount] };
        UpdateFighters();
        RunCommands();
        foreach (SceneTask task in _tasks.ToArray())
            UpdateTask(task);
        StepCount++;
        return _step;
    }

    private void UpdateFighters()
    {
        for (int role = 0; role < RoleCount; role++)
        {
            if (_roles[role] != 0)
                UpdateFighter(role);
        }
    }

    private void RelocateHeader()
    {
        int count = _memory.ReadU16(SceneFile);
        for (uint slot = 2; slot < count; slot++)
            _memory.WriteU32(SceneFile + slot * 4, _memory.ReadU32(SceneFile + slot * 4) + Relocation);
    }

    private uint HeaderSlot(int slot) => _memory.ReadU32(SceneFile + (uint)slot * 4);

    /// <summary>Copies the meshes and the starts of the streams (RenderBattleScene3D @ 0x800358B8).</summary>
    private void ReadEntries()
    {
        uint entry = HeaderSlot(2), count = _memory.ReadU16(SceneFile + 4), stream = 0;
        int primitive = 0;
        for (uint i = 0; i < count; i++, entry += 7 * 4)
        {
            uint id = _memory.ReadU32(entry);
            _memory.WriteU16(LengthMaximum + i * 2, (int)(id >> 16));
            _memory.WriteU32(Entries + i * 4, i + (id & 0xFFFF) * 0x100 + (uint)primitive * 0x1000000);
            int primitives = _memory.ReadS16(entry + 4);
            _memory.WriteU16(EntrySizes + i * 2, primitives);
            ReadPrimitives(entry, primitive, primitives);
            primitive += Math.Max(primitives, 0);

            uint start = _memory.ReadU32(entry + 24);
            if (start != 0)
            {
                _memory.WriteU32(Streams + stream * 4, start + Relocation + 4);
                _memory.WriteU16(Countdowns + stream * 2, _memory.ReadU16(start + Relocation + 2));
                stream++;
            }
        }
    }

    /// <summary>Goes through a list of segments: a pointer, then how many rows of how many cells it holds.</summary>
    private sealed class SegmentCursor
    {
        private readonly SceneMemory _memory;
        private readonly uint _stride, _cell;
        private uint _segment;
        private int _rows, _cells;

        public SegmentCursor(SceneMemory memory, uint segment, uint stride, uint cell)
        {
            (_memory, _segment, _stride, _cell) = (memory, segment, stride, cell);
            Open();
        }

        public uint Current { get; private set; }

        private void Open()
        {
            Current = _memory.ReadU32(_segment) + Relocation;
            _rows = _memory.ReadU16(_segment + _stride - 4);
            _cells = _memory.ReadU16(_segment + _stride - 2);
        }

        /// <summary>A row starts again at the first cell; after the last row comes the next segment.</summary>
        public void Next(bool isLast)
        {
            Current += _cell;
            if ((ushort)--_cells != 0)
                return;

            if ((ushort)--_rows != 0)
            {
                Current = _memory.ReadU32(_segment) + Relocation;
                _cells = _memory.ReadU16(_segment + _stride - 2);
            }
            else if (!isLast)
            {
                _segment += _stride;
                Open();
            }
        }
    }

    private void ReadPrimitives(uint entry, int first, int count)
    {
        if (count <= 0)
            return;

        uint meshList = _memory.ReadU32(entry + 16) + Relocation;
        var colors = new SegmentCursor(_memory, _memory.ReadU32(entry + 12) + Relocation, 8, 4);
        var meshes = new SegmentCursor(_memory, meshList, 16, 12);
        var textures = new SegmentCursor(_memory, _memory.ReadU32(entry + 20) + Relocation, 8, 8);
        // Every segment of an entry uses the vertices of the first one.
        uint vertices = _memory.ReadU32(meshList + 4) + Relocation;
        for (int i = 0; i < count; i++)
        {
            bool isLast = i == count - 1;
            uint polygon = Polygons + (uint)(first + i) * PolygonStride, vertex = Vertices + (uint)(first + i) * VertexStride;
            int kind = _memory.ReadU8(meshes.Current + 8);
            _memory.WriteU16(vertex + 6, kind);
            for (uint corner = 0; corner < 4; corner++)
            {
                _memory.WriteU32(polygon + 4 + corner * 0xC, _memory.ReadU32(colors.Current));
                colors.Next(isLast && corner == 3);
                _memory.WritePoint(vertex + corner * 8, _memory.ReadPoint(vertices + _memory.ReadU8(meshes.Current + corner) * 6u));
            }

            // A gouraud textured quad or triangle, half transparent.
            _memory.WriteU8(polygon + 7, kind == 0 ? 0x3E : 0x36);
            _memory.WriteU8(polygon + 3, kind == 0 ? 12 : 9);
            meshes.Next(isLast);
            if (!IsInFile(textures.Current))
            {
                _warnings.Add($"The primitive {first + i} has no texture coordinates in the file.");
                continue;
            }

            byte u = _memory.ReadU8(textures.Current), v = _memory.ReadU8(textures.Current + 2);
            int right = u + _memory.ReadU8(textures.Current + 4), bottom = v + _memory.ReadU8(textures.Current + 6);
            WriteUv(polygon, 0, u, v);
            WriteUv(polygon, 1, right, v);
            WriteUv(polygon, 2, u, bottom);
            WriteUv(polygon, 3, right, bottom);
            textures.Next(isLast);
        }
    }

    private bool IsInFile(uint address) => address >= SceneFile && address < SceneFile + _file.Length;

    private void WriteUv(uint polygon, uint corner, int u, int v)
    {
        _memory.WriteU8(polygon + 0xC + corner * 0xC, u);
        _memory.WriteU8(polygon + 0xD + corner * 0xC, v);
    }

    private void PlaceFighters(SceneCast cast)
    {
        SceneActor?[] actors = [cast.Attacker, null, null, cast.Target, null, null];
        cast.AttackerTeammates.Take(2).ToArray().CopyTo(actors, 1);
        cast.TargetTeammates.Take(2).ToArray().CopyTo(actors, TargetRole + 1);
        for (int role = 0; role < RoleCount; role++)
        {
            if (actors[role] is { } actor)
                PlaceFighter(role, actor);
        }

        for (int role = 0; role < RoleCount; role++)
        {
            if (_roles[role] != 0)
                _memory.WriteU32(_roles[role] + FighterTargetTask, _roles[role == 0 ? TargetRole : 0] - TaskHeader);
        }
    }

    private void PlaceFighter(int role, SceneActor actor)
    {
        uint archive = Archives + (uint)role * ArchiveStride, task = Fighters + (uint)role * FighterStride, fighter = task + TaskHeader;
        if (actor.Archive.Length > ArchiveStride)
            throw new InvalidDataException($"The archive of the character {actor.Character} is too large.");

        _memory.Map(archive, actor.Archive.ToArray());
        _roles[role] = fighter;
        _characters[role] = actor.Character;
        _memory.WriteU16(task, actor.Character);
        _memory.WriteU32(task + 8, fighter);
        uint tables = archive + _memory.ReadU32(archive), pictures = fighter + FighterPictures;
        _memory.WriteU32(fighter, archive);
        _memory.WriteU32(fighter + FighterFile, archive);
        _memory.WriteU32(fighter + FighterTables, tables);
        _memory.WriteU32(pictures + SceneStreams.Groups, Table(5));
        _memory.WriteU32(pictures + SceneStreams.Images, Table(0));
        _memory.WriteU32(pictures + SceneStreams.Delays, Table(6));
        _memory.WriteU32(pictures + SceneStreams.Sequences, Table(7));
        _memory.WriteU32(pictures + SceneStreams.HitSegments, Table(12));

        bool isAttackerTeam = role < TargetRole;
        _memory.WritePoint(fighter + FighterPosition, role == 0 ? AttackerStart : role == TargetRole ? TargetStart : default);
        _memory.WritePoint(fighter + FighterAngles, new ScenePoint(0, isAttackerTeam ? 0xC00 : 0x400, 0));
        _memory.WriteU32(fighter + FighterFlags, 0x4000000);
        _memory.WriteU16(fighter + FighterHold, 26);
        for (uint channel = 0; channel < 3; channel++)
            _memory.WriteU8(fighter + FighterTint + channel, 0x80);

        // The box the fighters may not leave.
        _memory.WritePoint(fighter + FighterMinimum, new ScenePoint(0x8001, 0xF448, 0x8001));
        _memory.WritePoint(fighter + FighterMaximum, new ScenePoint(0x7FFF, 0x78, 0x7FFF));
        WriteBindings(fighter, actor.Character);
        _memory.WriteU32(fighter + FighterNode + 0xC, task);
        _memory.WriteU32(fighter + FighterNode + 0x10, SceneHitTest.FighterHull);
        _hits.UpdateCell(fighter + FighterNode);
        _hits.Fighters.Insert(0, fighter + FighterNode);

        uint Table(uint index) => _streams.Resolve(fighter, _memory.ReadU32(tables + index * 4));
    }

    /// <summary>What the streams of a fighter can reach, by number (the table at +0x10 of its record).</summary>
    private void WriteBindings(uint fighter, int character)
    {
        uint[] offsets =
        [
            0x114, 0x11C, 0, 0x80, 0xD0, 0xB0, 0xB8, 0x134, 0x16B, 0, 0xF4, 0x124, 0x12C, 0xE0, 0xC0, 0x162, 0, 0x16A, 0x226, 0x176, 0, 0, 0x160, 0,
            0x138, 0xC8, 0x228, 0x224,
        ];
        _memory.WriteU32(fighter + 0xC, fighter + 0x10);
        for (uint slot = 0; slot < offsets.Length; slot++)
            _memory.WriteU32(fighter + 0x10 + slot * 4, fighter + offsets[slot]);
        // 16 is a value outside the record that no scene state uses; it stays on the record, where a use would show.
        _memory.WriteU32(fighter + 0x10 + 21 * 4, fighter - TaskHeader);
        _memory.WriteU32(fighter + 0x10 + 23 * 4, CharacterRows + (uint)(character - 1) * 8);
    }

    private void PlaceCamera()
    {
        _memory.WriteS32(CameraTarget, AttackerStart.X);
        _memory.WriteS32(CameraTarget + 4, 0);
        _memory.WriteS32(CameraTarget + 8, AttackerStart.Z);
        _memory.WriteS32(CameraDistance, 512);
        _memory.WritePoint(CameraAngles, new ScenePoint(192, 15338, 0));

        // The two palettes that turn: their colours are in VS.EXE.
        for (uint i = 0; i < 2; i++)
        {
            uint request = FixedPaletteRequests + i * PaletteRequestSize;
            _memory.WriteU32(request, FixedPalettes + i * 0x20);
            _memory.WriteU16(request + 4, 160 + (int)i * 16);
            _memory.WriteU16(request + 6, 483);
            _memory.WriteU16(request + 8, 2 << 8);
            _memory.WriteU16(request + 10, 8);
        }
    }

    private void ShowCamera()
    {
        for (uint i = 0; i < 6; i += 2)
            _memory.WriteU16(ShownAngles + i, _memory.ReadU16(CameraAngles + i));
        for (uint i = 0; i < 16; i += 4)
            _memory.WriteU32(ShownTarget + i, _memory.ReadU32(CameraTarget + i));
    }

    private SceneCamera ReadCamera() => new(_memory.ReadPoint(ShownAngles),
        new SceneVector(_memory.ReadS32(ShownTarget), _memory.ReadS32(ShownTarget + 4), _memory.ReadS32(ShownTarget + 8)),
        _memory.ReadS32(ShownDistance));

    /// <summary>The start of UpdateFighter: a fighter stays above the ground and in its box, but one that acts may go higher.</summary>
    private void KeepInBounds(uint fighter)
    {
        const uint height = FighterPosition + 2;
        if (_memory.ReadS16(fighter + height) > 0)
            _memory.WriteU16(fighter + height, 0);
        if (_memory.ReadU8(fighter + FighterState) == 0)
            _memory.WriteU16(fighter + height, Math.Max(_memory.ReadS16(fighter + height), _memory.ReadS16(fighter + FighterMinimum + 2)));
        for (uint axis = 0; axis <= 4; axis += 4)
        {
            short place = Math.Min(_memory.ReadS16(fighter + FighterPosition + axis), _memory.ReadS16(fighter + FighterMaximum + axis));
            _memory.WriteU16(fighter + FighterPosition + axis, Math.Max(place, _memory.ReadS16(fighter + FighterMinimum + axis)));
        }
    }

    /// <summary>UpdateHeldFighter @ 0x80050514.</summary>
    private void UpdateFighter(int role)
    {
        KeepInBounds(_roles[role]);
        uint fighter = _roles[role], target = _memory.ReadU32(_memory.ReadU32(fighter + FighterTargetTask) + 8), node = fighter + FighterNode;
        _memory.WriteU32(fighter + 0x18, target + FighterPosition);
        _memory.WriteU32(fighter + 0x60, target + FighterNode);
        byte state = _memory.ReadU8(fighter + FighterState);
        if (_memory.ReadU16(fighter + 4) == 0)
        {
            _streams.Start(fighter, _memory.ReadU32(_memory.ReadU32(fighter + FighterTables) + 0x38), state);
            _memory.WriteU8(fighter + FighterState + 1, state);
        }

        _memory.WriteU32(fighter + FighterFlags, _memory.ReadU32(fighter + FighterFlags) & 0x7FFFFFFF);
        _hits.Fighters.Remove(node);
        _streams.Step(fighter);
        _hits.Fighters.Insert(0, node);
        _hits.UpdateCell(node);
        uint pictures = fighter + FighterPictures;
        ((SceneFighterState?[])_step.Fighters)[role] = new SceneFighterState(
            role, _memory.ReadPoint(fighter + FighterPosition), _memory.ReadPoint(fighter + FighterAngles), _memory.ReadU8(fighter + FighterFlags),
            _memory.ReadU8(pictures + SceneStreams.SequenceNumber), _memory.ReadU8(pictures + SceneStreams.Picture), state,
            _memory.ReadU8(fighter + FighterTint), _memory.ReadU8(fighter + FighterTint + 1), _memory.ReadU8(fighter + FighterTint + 2),
            _memory.ReadS32(fighter + FighterDepth));
        _memory.WriteU16(fighter + 0x22A, 0);
    }

    private uint CreateTask(int number, TaskKind kind)
    {
        uint address = _nextTask;
        _nextTask += 0x100;
        if (address >= SpawnedTasks)
            throw new InvalidDataException($"'{_name}' has more effects than the evaluator can hold.");
        _tasks.Add(new SceneTask(address, _nextTaskId++, number, kind));
        return address;
    }

    /// <summary>Makes what the record of an attack event points to (SpawnAttackEventFromStream and CreateAttackEventTask).</summary>
    private void BindEvent(uint record)
    {
        _memory.WriteU32(record + 0xC, record + 0x80);
        uint[] offsets = [0x10, 0x40, 0x48, 0x60, 0x78, 0x7E, 0, 0x70, 0x50, 0x58, 0x7C];
        for (uint slot = 0; slot < offsets.Length; slot++)
            _memory.WriteU32(record + 0x80 + slot * 4, offsets[slot] == 0 ? 0 : record + offsets[slot]);
    }

    private (int X, int Y) CharacterScale(int role)
    {
        uint row = CharacterRows + (uint)(_characters[role] - 1) * 8;
        return (_memory.ReadS32(row), _memory.ReadS32(row + 4));
    }

    private void Draw(SceneTask task, ScenePoint position, uint group, (int X, int Y) scale, int cell = 0) =>
        _step.Sprites.Add(SceneSprites.Draw(task.Id,
            new SceneSprite(position, group, scale.X, scale.Y, task.Nearer, (cell & 0x80) != 0, (cell & 0x40) != 0), ReadBytes));

    private byte[] ReadBytes(uint address, int count) => Enumerable.Range(0, count).Select(i => _memory.ReadU8(address + (uint)i)).ToArray();

    private void UpdateTask(SceneTask task)
    {
        uint record = task.Address;
        if (task.Kind == TaskKind.Projectile)
        {
            UpdateProjectile(task);
            return;
        }

        if (task.Kind == TaskKind.Spawned)
        {
            UpdateSpawned(task);
            return;
        }

        // UpdateEffectStreamTask @ 0x8003FC88.
        _streams.Step(record);
        int frame = _memory.ReadU16(record + 4), flags = _memory.ReadU16(record + 0x50);
        if ((flags & 4) == 0)
        {
            ScenePoint position = _memory.ReadPoint(record + 0x3C);
            uint group = _memory.ReadU32(record + 0x28);
            _step.Effects.Add(new SceneEffectState(task.Id, task.Number, position, group, frame));
            // The flame of a fighter who loads its ki has the size of the attacker.
            const int flame = 4;
            Draw(task, position, group, task.Number == flame ? CharacterScale(0) : (0x1000, 0x1000));
        }

        bool ends;
        if (flags == 0)
        {
            ends = frame == 0;
            if (ends)
                _memory.WriteU32(_memory.ReadU32(record + 0x58), 0);
        }
        else
        {
            ends = (flags & 1) != 0 || ((flags & 2) != 0 && frame == 0);
            if (!ends && (flags & 0x20) != 0 && frame == 0)
                _memory.WriteU16(record + 4, _memory.ReadU16(record + 0x52));
        }

        if (ends)
            _tasks.Remove(task);
    }

    /// <summary>UpdateAttackEventStreamTask @ 0x80042D34, UpdateAttackEventScaledTask @ 0x80042E44, UpdateAttackEventCellTask @ 0x80042BF8.</summary>
    private void UpdateSpawned(SceneTask task)
    {
        uint record = task.Address;
        if (task.HasViews)
            _memory.WriteU8(record + 0x7E, _streams.ViewFrom(_memory.ReadS16(record + 0x4A)) & 0x3F);
        _streams.Step(record);
        ScenePoint position = _memory.ReadPoint(record + 0x40);
        uint group = _memory.ReadU32(record + 0x28);
        int frame = _memory.ReadU16(record + 4);
        _step.Effects.Add(new SceneEffectState(task.Id, task.Number, position, group, frame));
        // The game does not mirror the picture of a view.
        Draw(task, position, group, task.Scale);
        if (frame == 0 || (task.Holder.Address != 0 && _memory.ReadU8(task.Holder.Address) != task.Holder.Value))
            _tasks.Remove(task);
    }

    /// <summary>UpdateAttackEventTask @ 0x800429A8, for the projectiles a scene throws: they keep the first thing they hit.</summary>
    private void UpdateProjectile(SceneTask task)
    {
        uint record = task.Address;
        _memory.WriteU32(record + 0x78, _memory.ReadU32(record + 0x78) | 2);
        ScenePoint angles = _memory.ReadPoint(record + 0x48);
        _memory.WriteU8(record + 0x7E, _streams.ProjectileCell(angles) & 0x3F);
        _streams.Step(record);
        angles = _memory.ReadPoint(record + 0x48);
        _memory.WriteU8(record + 0x7E, _streams.ProjectileCell(angles));
        ScenePoint position = _memory.ReadPoint(record + 0x40);
        _step.Spawns.Add(new SceneSpawn(SceneSpawnKind.Projectile, -1, task.Number, position, angles));
        Draw(task, position, _memory.ReadU32(record + 0x28), task.Scale, _memory.ReadU8(record + 0x7E));
        if ((_memory.ReadU32(record + 0x78) & 0x80000000) != 0)
        {
            _projectileHit = _memory.ReadU32(record + 0x70);
            _memory.WritePoint(_projectileHit + 0x2C, _memory.ReadPoint(record + 0x50));
            _tasks.Remove(task);
        }
        else if (_memory.ReadU16(record + 4) == 0)
        {
            _tasks.Remove(task);
        }
    }

    public int NextRandom()
    {
        _random = unchecked(_random * 1103515245 + 12345);
        return (int)(_random >> 16) & 0x7FFF;
    }

    ScenePoint ISceneStreamHost.ShownCameraAngles => _memory.ReadPoint(ShownAngles);
    void ISceneStreamHost.PlaySound(uint record, int cue) => _step.Sounds.Add(new SceneSoundEvent(SceneSoundKind.Cue, 0, cue, 0));
    void ISceneStreamHost.PlayVoice(uint record, int slot, int tone) =>
        _step.Sounds.Add(new SceneSoundEvent(SceneSoundKind.FighterVoice, Array.IndexOf(_roles, record), tone, 0));

    void ISceneStreamHost.SpawnAfterimage(uint fighter) => Spawn(SceneSpawnKind.Afterimage, fighter, 0);

    /// <summary>SpawnAttackEventFromStream @ 0x800432B0.</summary>
    void ISceneStreamHost.SpawnAttack(uint fighter, uint data)
    {
        const int plain = 1, scaled = 2, byView = 8, inHand = 3, flame = 4;
        int kind = _memory.ReadU16(data), number = _memory.ReadU8(data + 2);
        if (kind is not (plain or scaled or byView) || number == inHand)
            throw new InvalidDataException($"'{_name}': the animation of a fighter starts the effect {number} of the kind {kind}, which is not supported.");

        uint record = _nextSpawnedTask;
        _nextSpawnedTask += 0x100;
        if (record >= Tasks + 0x40000)
            throw new InvalidDataException($"'{_name}' has more effects than the evaluator can hold.");
        ScenePoint origin = _memory.ReadPoint(Binding(3));
        _memory.WritePoint(record + 0x40, new ScenePoint(
            (short)(origin.X + (sbyte)_memory.ReadU8(data + 5)), (short)(origin.Y + (sbyte)_memory.ReadU8(data + 6)), (short)(origin.Z + (sbyte)_memory.ReadU8(data + 7))));
        _memory.WritePoint(record + 0x48, _memory.ReadPoint(Binding(4)));
        _memory.WriteU16(record + 0x7C, 0x20);
        BindEvent(record);
        var task = new SceneTask(record, _nextTaskId++, number, TaskKind.Spawned)
        {
            Nearer = _memory.ReadS32(data + 8),
            HasViews = kind == byView,
        };
        if (kind == scaled)
        {
            bool isAttacker = number == flame && (_memory.ReadU32(fighter + FighterFlags) & 0x4000000) != 0;
            uint scale = Binding(14);
            task = task with
            {
                Scale = isAttacker ? CharacterScale(0) : (_memory.ReadS32(scale), _memory.ReadS32(scale + 4)),
                Holder = (Binding(12), _memory.ReadU8(data + 13)),
            };
        }

        _tasks.Add(task);
        _streams.Start(record, EffectTable, number);

        uint Binding(uint operand) => _memory.ReadU32(_memory.ReadU32(fighter + 0xC) + _memory.ReadU8(data + operand) * 4u);
    }

    void ISceneStreamHost.SnapToAttacker(uint record) =>
        throw new InvalidDataException($"'{_name}': a projectile of the scene goes back to the hand of its fighter, which is not supported.");

    private void Spawn(SceneSpawnKind kind, uint fighter, int number) =>
        _step.Spawns.Add(new SceneSpawn(kind, Array.IndexOf(_roles, fighter), number,
            _memory.ReadPoint(fighter + FighterPosition), _memory.ReadPoint(fighter + FighterAngles)));
}
