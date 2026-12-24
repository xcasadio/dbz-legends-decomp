using System.Buffers.Binary;
using DbzLegendsGame.Battle;
using static DbzLegendsConverter.FighterMeleeStreams;

namespace DbzLegendsConverter;

/// <summary>
/// The values of the melee for the gameplay assembly, in seconds and in world units, read from VS.EXE: the movements and the
/// times in the animation streams, the costs and the contributions in the tables of the fighters
/// (docs/FIGHTER_MELEE_COMBAT.md).
/// </summary>
public sealed record BattleMeleeSource(BattleMeleeSettings Settings, FighterMeleeTable Fighters)
{
    // SpendFighterKi @ 0x8004A108 and AddSlotGaugeContribution @ 0x8004E108: one byte per action, one row per fighter number.
    private const uint KiAddress = 0x80083968, GaugeAddress = 0x800835E4;
    private const int KiStride = 12, GaugeStride = 16;
    private const int KiFactor = 100;

    // The value x 111, then x 6. The game divides by the blows of one attack, 6 or 50, so this is for a whole attack.
    private const int GaugeFactor = 111 * 6;

    // A blast of power 1 adds 111 / 5 x 6.
    private const float ShotGauge = 111 * 6 / 5f;

    // SoundAtbBankLoadStep @ 0x8005F068: the first sector of the voice bank of each fighter number.
    private const uint VoiceBankAddress = 0x80084BC0;
    private const int VoiceBankSectors = 12;

    // The table of the hit segments, common to every archive (entry 12): the list 5, which is the same as the list 6.
    // A list is a count, then 16-bit values: follows the movement; side, height (down) and front of the start; the same for
    // the length.
    private const uint BlowSegmentAddress = 0x80101D4C;

    // The rushes that turn go through 8 places around the opponent, and the other one through 4, one place per blow.
    private const int PlacesPerTurn = 8, PlacesPerSway = 4;

    // The blow can only land while a picture that carries a hit segment is shown: from this step of the test, for this many
    // steps. Up, the second and third pictures of four, two steps each; down, all of them; away, the third one of four, one
    // step each.
    private static readonly (int Delay, int Steps) UpPictures = (2, 4), DownPictures = (0, int.MaxValue), AwayPictures = (1, 1);

    /// <summary>The blows of a rush: the game divides its cost and its contribution by 50.</summary>
    private const int RushBlows = 50;

    private static readonly ExeConstant[] Constants =
    [
        // FUN_8004bd3c @ 0x8004BD3C: the ki for a launch out of a rush. The chase, the counter and the escape test the same.
        new("ActionKi", 0x8004BD98, 0x2843, "slti v1,v0,0x190"),
        // FUN_8004d9f4 @ 0x8004D9F4: the first count of a chain, and the dizziness of each blow of a chain.
        new("ComboFirst", 0x8004DD20, 0x3403, "ori v1,zero,0x2"),
        new("ComboDizzySteps", 0x8004DD88, 0x2483, "addiu v1,a0,0xc"),
        // UpdateFighterComboTimer @ 0x80050A14: the count goes under zero, one step late.
        new("ComboTimer", 0x80050A44, 0x3403, "ori v1,zero,0x14"),
        new("ComboMaximum", 0x8005A6CC, 0x3402, "ori v0,zero,0x63"),
        // FUN_8004d0fc @ 0x8004D0FC: how many steps of presses are searched.
        new("CounterSteps", 0x8004D130, 0x3403, "ori v1,zero,0x5"),
        // EnterFighterState1C @ 0x8004AA9C, out of a reaction: the movement of the escape goes on for one step more.
        new("EscapeTimer", 0x8004ACC0, 0x3403, "ori v1,zero,0x5"),
        new("EscapeSpeed", 0x8004ACCC, 0x3403, "ori v1,zero,0x32"),
        // DeliverPendingHitEvent @ 0x8004E758.
        new("TargetLockSteps", 0x8004EE28, 0x3403, "ori v1,zero,0x3c"),
    ];

    // The division by 50 of the cost and of the contribution of a rush.
    private static readonly ExeFormula[] Formulas =
    [
        new("RushBlows", 0x8004A3EC, 0x3C0451EB, 0x3484851F),
        new("RushBlows", 0x8004E41C, 0x3C0451EB, 0x3484851F),
    ];

    /// <param name="stepsPerSecond">The rate of the game, whose values are per step.</param>
    /// <exception cref="InvalidDataException">VS.EXE is not the expected one; the message names the value or the state.</exception>
    public static BattleMeleeSource Read(string vsExePath, double stepsPerSecond)
    {
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        Check(executable, vsExePath);
        executable.CheckFormulas(Formulas);
        return new BattleMeleeSource(ReadSettings(executable, stepsPerSecond), ReadFighters(executable));
    }

    private static BattleMeleeSettings ReadSettings(PsxExecutable executable, double rate)
    {
        IReadOnlyDictionary<string, int> values = executable.ReadConstants(Constants);
        short[] segment = ReadShorts(executable, "the blow segment", BlowSegmentAddress, 8);
        // Farther than this at the end of its approach, the attack strikes the air.
        int catchDistance = At(0x80102F9C, Operation.BranchIf).Value(4);

        float Seconds(int steps) => (float)(steps / rate);
        float Speed(double perStep) => (float)(perStep * rate);
        float Gravity(double perStep) => (float)(perStep * rate * rate);
        Record At(uint address, Operation operation) => FighterMeleeStreams.Read(executable, address, operation);
        // The payloads: the front of a movement is at 6 and its height, down, at 4; for a place they are at 4 and 2.
        int Forward(uint address) => At(address, Operation.MoveBy).Value(6);
        int Up(uint address) => -At(address, Operation.MoveBy).Value(4);
        int Along(uint address) => At(address, Operation.MoveAlong).Value(6);
        int Length(uint address) => At(address, Operation.End).LastStep;

        // The strike comes after the approach, whose last step is given. The record that follows a hit jumps to a later step.
        MeleeAttack Launch(int windup, Record approach, double speed, double rise, uint place, uint test, (int Delay, int Steps) pictures, uint jump, uint end)
        {
            Record hit = At(test, Operation.HitTest);
            int start = hit.FirstStep - 1 + pictures.Delay - approach.LastStep;
            return new MeleeAttack
            {
                WindupSeconds = Seconds(windup),
                ApproachSeconds = Seconds(approach.LastStep - windup),
                ApproachSpeed = Speed(speed),
                ApproachRiseSpeed = Speed(rise),
                StrikeDistance = -At(place, Operation.PlaceAt).Value(4),
                StrikeHeight = -At(place, Operation.PlaceAt).Value(2),
                HitStartSeconds = Seconds(start),
                HitEndSeconds = Seconds((int)Math.Min(hit.LastStep - approach.LastStep, (long)start + pictures.Steps)),
                AfterHitSeconds = Seconds(Length(end) - At(jump, Operation.BranchIf).Value(2) + 1),
                MissSeconds = Seconds(Length(end) - approach.LastStep),
            };
        }

        MeleeBounce Bounce(uint first, uint next)
        {
            int slowing = -Up(next);
            return new MeleeBounce { Speed = Speed(Up(first) + slowing / 2.0), Gravity = Gravity(slowing) };
        }

        Record blow = At(0x8010465C, Operation.BranchOnStep);
        Record sway = At(0x80104ADC, Operation.PlaceAt);
        Record fall = At(0x80103A48, Operation.Move);
        int fallGravity = -Up(0x8010389C);
        return new BattleMeleeSettings
        {
            ActionKi = values["ActionKi"],
            BlowBackLength = -segment[4],
            BlowFrontLength = segment[4] + segment[7],
            BlowHeight = -segment[3],
            DownBlowLength = -Up(0x80103458),
            CatchDistance = catchDistance,
            // The game puts the attacker at its place in one step.
            HomingSpeed = Speed(catchDistance),
            Strike = new MeleeAttack
            {
                WindupSeconds = 0, ApproachSeconds = 0, ApproachSpeed = 0, ApproachRiseSpeed = 0, StrikeDistance = 0, StrikeHeight = 0,
                HitStartSeconds = 0,
                HitEndSeconds = Seconds(At(0x80102D10, Operation.HitTest).LastStep),
                AfterHitSeconds = null,
                MissSeconds = Seconds(Length(0x80102D6C)),
            },
            LaunchUp = Launch(0, At(0x80102F84, Operation.Move), Forward(0x80102EFC), 0,
                0x80102FB0, 0x80102FE8, UpPictures, 0x8010301C, 0x80103054),
            LaunchDown = Launch(0, At(0x801033EC, Operation.Move), Forward(0x801033DC), Up(0x801033DC),
                0x80103420, 0x80103468, DownPictures, 0x8010349C, 0x801034D4),
            LaunchForward = Launch(At(0x80104034, Operation.Move).LastStep, At(0x801040D4, Operation.Move), Forward(0x8010404C), 0,
                0x80104108, 0x801041C0, AwayPictures, 0x801041F4, 0x80104214),
            Rush = new MeleeRush
            {
                Blows = RushBlows,
                BlowSeconds = Seconds(blow.Value(2)),
                Seconds = Seconds(Length(0x801047D0)),
                Distance = -At(0x80104740, Operation.PlaceAt).Value(4),
                TurnSeconds = Seconds(PlacesPerTurn * blow.Value(2)),
                SwayDistance = sway.Value(0),
                SwaySeconds = Seconds(PlacesPerSway * blow.Value(2)),
                RiseSpeed = Speed(Up(0x80103B24)),
                SinkSpeed = Speed(-Up(0x80103B48)),
                PushSpeed = Speed(-Forward(0x80103B6C)),
            },
            Chase = new MeleeChase
            {
                Speed = Speed(Along(0x80104F6C)),
                Distance = At(0x80104F20, Operation.BranchIf).Value(4),
                // At the very moment of the hit the opponent is still near.
                MinimumSeconds = Seconds(1),
            },
            Dust = new MeleeDust
            {
                // The record starts the effect again at each of its steps.
                SpacingSeconds = Seconds(1),
                ChaseSeconds = Seconds(At(0x80104FD8, Operation.StartEffect).Steps),
                ChaseCycleSeconds = Seconds(Length(0x80105090)),
            },
            Reactions = new MeleeReactions
            {
                StaggerSeconds = Seconds(Length(0x80103C08)),
                StaggerPushSpeed = Speed(-Forward(0x80103AF4)),
                StaggerPushSeconds = Seconds(At(0x80103BD8, Operation.Move).Steps),
                GuardPushSpeed = Speed(Along(0x80102A50)),
                GuardPushSeconds = Seconds(At(0x80102A60, Operation.Move).Steps),
                LaunchSpeed = Speed(Up(0x801037A0)),
                LaunchUpSeconds = Seconds(Length(0x80103828)),
                LaunchForwardSeconds = Seconds(Length(0x80104624)),
                // The speed grows at each step: the same places come from a first speed and a gravity.
                FallSpeed = Speed(-Up(0x8010388C) - fallGravity / 2.0),
                FallGravity = Gravity(fallGravity),
                Bounces = [Bounce(0x80103934, 0x8010395C), Bounce(0x8010396C, 0x8010397C)],
                LieSeconds = Seconds(Length(0x80103A60) - fall.LastStep),
                GetUpSeconds = Seconds(Length(0x80103EA4)),
            },
            Combo = new MeleeCombo
            {
                First = values["ComboFirst"],
                Maximum = values["ComboMaximum"],
                Seconds = Seconds(values["ComboTimer"] + 1),
                DizzySeconds = Seconds(values["ComboDizzySteps"]),
            },
            CounterSeconds = Seconds(values["CounterSteps"]),
            CounterApproachSeconds = Seconds(At(0x801031D0, Operation.Move).LastStep),
            EscapeSeconds = Seconds(values["EscapeTimer"] + 1),
            EscapeSpeed = Speed(values["EscapeSpeed"]),
            TargetLockSeconds = Seconds(values["TargetLockSteps"]),
            ShotGauge = ShotGauge,
        };
    }

    private static FighterMeleeTable ReadFighters(PsxExecutable executable)
    {
        const int count = BattleFlightConstants.FighterCount;
        byte[] ki = executable.ReadBytes("the ki costs", KiAddress, (count + 1) * KiStride).ToArray();
        byte[] gauge = executable.ReadBytes("the gauge contributions", GaugeAddress, (count + 1) * GaugeStride).ToArray();
        short[] banks = ReadShorts(executable, "the voice banks", VoiceBankAddress, count + 1);

        return new FighterMeleeTable
        {
            Fighters = Enumerable.Range(1, count).Select(number =>
            {
                float Ki(int column) => ki[number * KiStride + column] * KiFactor;
                float Gauge(int column) => gauge[number * GaugeStride + column] * GaugeFactor;
                if (banks[number] % VoiceBankSectors != 0)
                    throw new InvalidDataException($"The voice bank of the fighter {number} starts at the sector {banks[number]}.");
                return new FighterMeleeStats
                {
                    Number = number,
                    Ki = Values(Ki, 0, 3, 4, 2, 5, 6, 7),
                    CounterKi = Ki(10),
                    EscapeKi = Ki(9),
                    AssistKi = Ki(11),
                    Gauge = Values(Gauge, 0, 3, 4, 2, 5, 6, 7),
                    AuraGauge = Values(Gauge, 0, 9, 10, 8, 11, 12, 13),
                    CounterGauge = Gauge(14),
                    AuraCounterGauge = Gauge(15),
                    VoiceBank = banks[number] / VoiceBankSectors + 1,
                };
            }).ToArray(),
        };
    }

    private static MeleeAttackValues Values(Func<int, float> column, int strike, int up, int down, int forward, int rushForward, int clockwise, int counterclockwise)
        => new()
        {
            Strike = column(strike), LaunchUp = column(up), LaunchDown = column(down), LaunchForward = column(forward),
            RushForward = column(rushForward), RushClockwise = column(clockwise), RushCounterclockwise = column(counterclockwise),
        };

    private static short[] ReadShorts(PsxExecutable executable, string name, uint address, int count)
    {
        ReadOnlySpan<byte> bytes = executable.ReadBytes(name, address, count * sizeof(short));
        var values = new short[count];
        for (int i = 0; i < count; i++)
            values[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes[(i * sizeof(short))..]);
        return values;
    }
}
