using PsxTools;

namespace DbzLegendsConverter;

/// <summary>
/// The animations of the flight states, the same for every fighter: which pictures of which sequence, and for how long.
/// They were read in the animation streams of VS.EXE, then checked picture by picture in the emulator on 2026-12-23
/// (openspec/changes/add-battle-flight, tasks 1.1 and 1.2).
/// </summary>
public static class FighterFlightAnimations
{
    public const string ForwardStart = "forward-start";
    public const string Forward = "forward";
    public const string ForwardSteep = "forward-steep";
    public const string BackStart = "back-start";
    public const string BackOnGround = "back-ground";
    public const string BackInAir = "back-air";
    public const string ChargeStart = "charge-start";
    public const string Charge = "charge";
    public const string Exhausted = "exhausted";

    /// <summary>The flight never shows this sequence: its role is unknown, so it keeps its number.</summary>
    public const string Sequence15 = "sequence-15";

    /// <param name="FirstPicture">The first picture of the sequence that the game shows.</param>
    /// <param name="DelayRow">The row of the delay table that gives the time of each picture.</param>
    /// <param name="HeldSteps">For a single picture played once: how long the game shows it, instead of its delay.</param>
    public readonly record struct Definition(string Name, int Sequence, int FirstPicture, int PictureCount, int DelayRow, int HeldSteps = 0)
    {
        public bool Loops => HeldSteps == 0;
    }

    public static readonly IReadOnlyList<Definition> Definitions = new[]
    {
        // State 2, one pass of two steps, then the loop, which the dash also uses.
        new Definition(ForwardStart, 3, 0, 1, 0, HeldSteps: 2),
        new Definition(Forward, 5, 0, 2, 0),
        // Beyond 45 degrees. The stream moves on in the step that chooses the sequence: its first picture is never seen,
        // and the two others are the same image.
        new Definition(ForwardSteep, 2, 1, 1, 0, HeldSteps: 2),
        // State 10. The start is only for a fighter that comes from a state over 0x11. The loop keeps the rhythm of the
        // idle animation before it.
        new Definition(BackStart, 4, 0, 1, 0, HeldSteps: 2),
        new Definition(BackOnGround, 6, 0, 2, 3),
        new Definition(BackInAir, 6, 0, 2, 1),
        // States 0x1D and 0x1E: the first picture for one step, then the two others.
        new Definition(ChargeStart, 16, 0, 1, 0, HeldSteps: 1),
        new Definition(Charge, 16, 1, 2, 0),
        // State 0x20.
        new Definition(Exhausted, 14, 0, 2, 2),
        // In the stream of the state 0x1D, behind a branch that is always taken (0x80102AC0).
        new Definition(Sequence15, 15, 0, 2, 0),
    };

    // The state numbers of the game, and the stream every archive gives them.
    private static readonly (int State, uint Address)[] Streams =
    [
        (0x02, 0x80102100), (0x0A, 0x801024E4), (0x1C, 0x80102898), (0x1D, 0x80102AA4), (0x1E, 0x80102B10), (0x20, 0x80103EA8),
    ];

    // The operations the definitions come from: first and last step, payload size and operation, payload. Operation 2
    // chooses a sequence and a delay row, 3 moves on, with a loop when the second byte is 1, 5 branches.
    private static readonly (uint Address, string Bytes)[] Operations =
    [
        (0x80102314, "010001000602" + "030003000000"),
        (0x80102364, "010001000602" + "030002000000"),
        (0x80102370, "010002000203" + "0300"),
        (0x801023B4, "010001000602" + "030005000000" + "010002000603" + "030101000000"),
        (0x8010264C, "010001000602" + "030004000000" + "010002000203" + "0300"),
        (0x80102690, "010001000602" + "030406030000" + "010001000603" + "030102000000"),
        (0x801028C4, "010001000602" + "030005000000"),
        (0x80102920, "010003000603" + "030101000000"),
        (0x80102AC0, "01000A000E05" + "00000100" + "00000000" + "102B1080" + "0000"),
        (0x80102AF4, "010001000602" + "03000F000000" + "010014000603" + "030101000000"),
        (0x80102B34, "010001000602" + "030010000000"),
        (0x80102B60, "050014000603" + "030102010000"),
        (0x80103EA8, "010001000602" + "03000E020000"),
        (0x80103EC4, "010003000603" + "030101000000"),
    ];

    /// <exception cref="InvalidDataException">VS.EXE holds other operations; the message names the address.</exception>
    public static void CheckStreams(string vsExePath)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        foreach ((uint address, string text) in Operations)
        {
            byte[] expected = Convert.FromHexString(text);
            ReadOnlySpan<byte> found = executable.ReadBytes("FlightStreams", address, expected.Length);
            int difference = found.CommonPrefixLength(expected);
            if (difference < expected.Length)
                throw new InvalidDataException(
                    $"'{vsExePath}': 'FlightStreams' at 0x{address + difference:X8} holds 0x{found[difference]:X2}, expected 0x{expected[difference]:X2}.");
        }
    }

    /// <summary>The pictures of an archive for each definition.</summary>
    /// <exception cref="InvalidDataException">The archive uses other streams, or a sequence is too short; the message names
    /// <paramref name="file"/>.</exception>
    public static IReadOnlyList<FighterAnimation> Read(FighterArchive archive, string file)
    {
        ArgumentNullException.ThrowIfNull(archive);
        foreach ((int state, uint address) in Streams)
        {
            if (archive.StreamAddress(state) != address)
                throw new InvalidDataException(
                    $"'{file}': the animation stream of the state 0x{state:X} is at 0x{archive.StreamAddress(state):X8}, expected 0x{address:X8}.");
        }

        return Definitions
            .Select(definition => new FighterAnimation(
                definition.Name,
                Enumerable.Range(0, FighterArchiveLoader.ViewCount).Select(view => ReadView(archive, file, definition, view)).ToArray(),
                definition.Loops))
            .ToArray();
    }

    private static IReadOnlyList<FighterPicture> ReadView(FighterArchive archive, string file, Definition definition, int view)
    {
        IReadOnlyList<FighterFrame> frames = archive.Sequences[view][definition.Sequence];
        if (frames.Count < definition.FirstPicture + definition.PictureCount)
            throw new InvalidDataException(
                $"'{file}': '{definition.Name}' needs {definition.FirstPicture + definition.PictureCount} pictures, the sequence {definition.Sequence} has {frames.Count} in view {view}.");

        return Enumerable.Range(definition.FirstPicture, definition.PictureCount)
            .Select(i => new FighterPicture(
                view, frames[i], archive.Group(frames[i].Group), archive.DecodeImage(view, frames[i]),
                definition.Loops ? archive.Delay(definition.DelayRow, i) + 1 : definition.HeldSteps))
            .ToArray();
    }
}
