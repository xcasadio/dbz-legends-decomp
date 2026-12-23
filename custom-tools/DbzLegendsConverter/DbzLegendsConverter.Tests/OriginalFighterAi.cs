namespace DbzLegendsConverter.Tests;

/// <summary>
/// The draws of the original game, written again from its code to compare their frequencies with those of the rules of the
/// remake: SelectAiDistanceBandCommand @ 0x80024C78, SelectAiColumn5Command, SelectAiLowKiCommand @ 0x8002575C,
/// 0x8002631C and the rush after a strike in SelectAiFighterCommand @ 0x80023890. The commands are the numbers of the game.
/// </summary>
/// <param name="rows">One row of bytes for each table, in the order of <see cref="FighterAiConstants.Variants"/>.</param>
internal sealed class OriginalFighterAi(IReadOnlyList<byte[]> rows, Random random)
{
    public const int Nothing = -1, Idle = 0, Forward = 2, Back = 10, Strike = 0x13, Guard = 0x17, Charge = 0x1D, Shot = 0x21;
    public const int RushClockwise = 0x23, RushCounterclockwise = 0x24, RushForward = 0x25, LaunchUp = 0x26, LaunchDown = 0x27, LaunchForward = 0x28;

    private int Rand() => random.Next(0x8000);

    private bool Roll(int percent) => Rand() % 101 < percent;

    /// <param name="ki">In hundreds.</param>
    public (int Command, bool Aura, bool Retreat) Act(int distance, int heightGap, int ki, bool isTargetActing, bool isTargetExhausted)
    {
        int draw = Rand() % 101;
        if (distance >= 0x60)
            return distance < 0x200 ? ActFar(rows[5], draw, ki) : ActFar(rows[6], draw, ki);

        bool isNear = distance < 0x30;
        byte[] row = isNear ? rows[3] : rows[4];
        if (ki < row[0])
        {
            if (isTargetExhausted)
                return (Charge, false, false);
            return Roll(row[1]) ? (Back, ki >= 0x14 && Roll(row[2]), true) : (Nothing, false, false);
        }

        if (heightGap >= 0x19)
            return ActFar(rows[5], draw, ki);
        if (isTargetActing && Roll(row[3]))
            return (Guard, false, false);
        int[] commands = isNear ? [LaunchForward, LaunchUp, LaunchDown, Strike, Shot, Forward, Back] : [LaunchForward, LaunchUp, LaunchDown, Shot, Forward, Back];
        int start = isNear ? 8 : 4, sum = 0;
        for (int i = 0; i < commands.Length; i++)
        {
            sum += row[start + i];
            if (draw < sum)
                return (commands[i], false, false);
        }

        return (Idle, false, false);
    }

    private (int Command, bool Aura, bool Retreat) ActFar(byte[] row, int draw, int ki)
    {
        if (ki < row[0] && Roll(row[1]))
            return (Charge, false, false);
        if (draw < row[2])
            return (Shot, false, false);
        if (draw < row[2] + row[3])
            return (Forward, ki >= row[7] && Roll(row[8]), false);
        return (draw < row[2] + row[3] + row[4] ? Back : Idle, false, false);
    }

    public int FollowUp(int previous)
    {
        int row = previous switch { LaunchForward => 0, LaunchUp => 1, LaunchDown => 2, RushForward => 3, RushClockwise => 4, _ => 5 };
        int draw = Rand() % 101, sum = 0;
        int[] commands = [LaunchForward, LaunchUp, LaunchDown, RushForward, RushClockwise];
        for (int i = 0; i < commands.Length; i++)
        {
            sum += rows[8][row * 6 + i];
            if (draw < sum)
                return commands[i];
        }

        return RushCounterclockwise;
    }

    public int RushAfterStrike()
    {
        int draw = Rand() % 101;
        byte[] row = rows[3];
        return draw < row[5] ? RushForward : draw < row[5] + row[6] ? RushClockwise : draw < row[5] + row[6] + row[7] ? RushCounterclockwise : Nothing;
    }

    public bool GoesOn(int comboLength) => Roll(rows[7][Math.Clamp(comboLength - 1, 0, 8)]);

    /// <summary>The steps before going on after an attack that hit.</summary>
    public int FollowUpSteps(int elapsed)
    {
        while (elapsed < Rand() % 100)
            elapsed++;
        return elapsed;
    }
}
