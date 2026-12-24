using PsxTools;

namespace DbzLegendsConverter;

/// <summary>The commands on the primitives: their places, corners, colours, textures and pictures.</summary>
public sealed partial class SceneEvaluator
{
    private const int PrimitiveCount = 256, FirstFreePicture = 4;

    private readonly PrimitivePlace[] _places = Enumerable.Repeat(new PrimitivePlace(null, true), PrimitiveCount).ToArray();

    /// <param name="World">Null for a primitive placed on the screen.</param>
    /// <param name="IsDepthKnown">Whether the depth table holds a depth, and not what is added to the one of the distance.</param>
    private readonly record struct PrimitivePlace(ScenePlacement? World, bool IsDepthKnown, int FixedCorners = 0);

    private int EntryFirst(int entry) => _memory.ReadU8(Entries + (uint)entry * 4 + 3);
    private int EntryGroup(int entry) => _memory.ReadU8(Entries + (uint)entry * 4 + 2);
    private int EntryPart(int entry) => _memory.ReadU8(Entries + (uint)entry * 4 + 1);
    private int EntrySize(int entry) => _memory.ReadS16(EntrySizes + (uint)entry * 2);

    /// <summary>The primitives of a command: a range of them, those of a range of entries, or those of the entries of a group.</summary>
    private IEnumerable<int> Select(int mode, int id, int count)
    {
        switch (mode)
        {
            case 0:
                for (int i = id; i < id + count; i++)
                    yield return i;
                break;
            case 1:
                for (int entry = id; entry < id + count; entry++)
                {
                    for (int i = 0; i < EntrySize(entry); i++)
                        yield return EntryFirst(entry) + i;
                }

                break;
            case 2:
                for (int entry = 0; entry < EntryCount; entry++)
                {
                    if (EntryGroup(entry) != id)
                        continue;
                    for (int i = 0; i < EntrySize(entry); i++)
                        yield return EntryFirst(entry) + i;
                    if (count-- == 1)
                        break;
                }

                break;
        }
    }

    private static uint PolygonOf(int primitive) => Polygons + (uint)primitive * PolygonStride;

    private int FindGroup(int group)
    {
        for (int entry = 0; entry < EntryCount; entry++)
        {
            if (EntryGroup(entry) == group)
                return entry;
        }

        return -1;
    }

    /// <summary>load_set: puts a picture or palettes of the file in the video memory.</summary>
    private void LoadTexture(ushort[] w, int flags)
    {
        int width = (short)w[3], height = (short)w[4];
        byte[] data = _file[(int)(HeaderSlot((short)w[5]) - SceneFile)..];
        if ((flags & 1) != 0)
            data = LzssDecompressor.Decompress(data);
        // Some pictures of the file are a little shorter than their place: the end of the place keeps what it had.
        var words = new ushort[Math.Min(width * height, data.Length / 2)];
        for (int i = 0; i < words.Length; i++)
            words[i] = (ushort)(data[i * 2] | (data[i * 2 + 1] << 8));
        _step.Textures.Add(new SceneTextureLoad(w[1], w[2], width, height, words));
    }

    /// <summary>cul_set: gives a place, a rotation and a scale to the primitives of a group.</summary>
    private void PlaceGroup(ushort[] w, int flags)
    {
        int count = Value(w[1], (flags & 0x10) != 0), bias = Value(w[2], (flags & 0x40) != 0), selectors = (short)w[3];
        uint position = PositionOf(selectors & 0x3F), angles = AnglesOf((selectors >> 6) & 0x1F), scale = Scales + (uint)((selectors >> 11) & 0xF) * 8;
        int entry = FindGroup(flags & 0xF);
        if (position == 0 || angles == 0 || entry < 0)
            return;

        var placement = new ScenePlacement(_memory.ReadPoint(position), _memory.ReadPoint(angles), _memory.ReadPoint(scale), (flags & 0x80) != 0);
        for (int i = 0; i < count; i++)
        {
            int primitive = EntryFirst(entry) + i;
            _places[primitive] = new PrimitivePlace(placement, false);
            _memory.WriteU16(Depths + (uint)primitive * 2, bias);
            for (uint corner = 0; corner < 4; corner++)
                _memory.WriteU32(PolygonOf(primitive) + 8 + corner * 0xC, 0);
        }
    }

    /// <summary>pri_set: draws the primitives of a group.</summary>
    private void DrawGroup(ushort[] w, int flags)
    {
        bool isVariable = (flags & 0x10) != 0;
        int count = Value(w[1], isVariable), group = isVariable ? flags & 0xF : flags, entry = FindGroup(group);
        if (entry < 0)
            return;

        var primitives = new List<ScenePrimitive>();
        for (int i = 0; i < count; i++)
        {
            int primitive = EntryFirst(entry) + i;
            if (_places[primitive].IsDepthKnown && _memory.ReadS16(Depths + (uint)primitive * 2) is <= 0 or >= ScreenDepths)
                continue;
            primitives.Add(ReadPrimitive(primitive));
        }

        if (primitives.Count > 0)
            _step.Draws.Add(new SceneDraw(entry, group, EntryFirst(entry), primitives));
    }

    private ScenePrimitive ReadPrimitive(int primitive)
    {
        uint polygon = PolygonOf(primitive), vertex = Vertices + (uint)primitive * VertexStride;
        PrimitivePlace place = _places[primitive];
        byte code = _memory.ReadU8(polygon + 7);
        short depth = _memory.ReadS16(Depths + (uint)primitive * 2);
        return new ScenePrimitive(
            _memory.ReadU16(vertex + 6), place.World,
            new SceneCorners(_memory.ReadPoint(vertex), _memory.ReadPoint(vertex + 8), _memory.ReadPoint(vertex + 16), _memory.ReadPoint(vertex + 24)),
            new SceneCorners(Screen(0), Screen(1), Screen(2), Screen(3)),
            Color(0), Color(1), Color(2), Color(3), Uv(0), Uv(1), Uv(2), Uv(3),
            _memory.ReadU16(polygon + 0xE), _memory.ReadU16(polygon + 0x1A), (code & 2) != 0, (code & 1) != 0,
            place.IsDepthKnown ? depth : null, place.IsDepthKnown ? 0 : depth) { FixedCorners = place.FixedCorners };

        ScenePoint Screen(uint corner) => new(_memory.ReadS16(polygon + 8 + corner * 0xC), _memory.ReadS16(polygon + 10 + corner * 0xC), (short)0);
        uint Color(uint corner) => _memory.ReadU32(polygon + 4 + corner * 0xC) & 0xFFFFFF;
        ushort Uv(uint corner) => _memory.ReadU16(polygon + 0xC + corner * 0xC);
    }

    /// <summary>tpclut_set: the palette and the page of the texture.</summary>
    private void SetTexture(ushort[] w, int flags)
    {
        ushort clut = Resolve(w[2], 0x40), page = Resolve(w[3], 0x80);
        foreach (int primitive in Select((flags >> 4) & 3, w[1] & 0xFF, w[1] >> 8))
        {
            Set(PolygonOf(primitive) + 0xE, clut);
            Set(PolygonOf(primitive) + 0x1A, page);
        }

        // The high bit leaves the value as it is.
        ushort Resolve(ushort value, int variableFlag) => (flags & variableFlag) != 0 && (value & 0x8000) == 0 ? (ushort)Variable((short)value) : value;

        void Set(uint at, ushort value)
        {
            if ((value & 0x8000) == 0)
                _memory.WriteU16(at, Math.Max((int)Operate(_memory.ReadS16(at), flags & 0xF, value), 0));
        }
    }

    /// <summary>rgb_set: one operation on the four corners.</summary>
    private void SetColor(ushort[] w, int flags)
    {
        int id = w[1] & 0xFF, count = w[1] >> 8, mode = (flags >> 4) & 3, code = w[3] >> 8;
        int[] values = [w[2] & 0xFF, (sbyte)(w[2] >> 8), w[3] & 0xFF];
        // The entry only gives the first primitive here: the count is not a count of entries.
        IEnumerable<int> primitives = mode == 1 ? Enumerable.Range(FirstOfEntry(id), count) : Select(mode, id, count);
        foreach (int primitive in primitives)
        {
            for (uint corner = 0; corner < 4; corner++)
            {
                uint color = PolygonOf(primitive) + 4 + corner * 0xC;
                for (uint channel = 0; channel < 3; channel++)
                    ChangeColor(color + channel, flags & 0xF, values[channel]);
                byte bits = _memory.ReadU8(color + 3);
                if ((flags & 0x40) != 0)
                    bits = (byte)((bits & 0xFE) | (code & 1));
                if ((flags & 0x80) != 0)
                    bits = (byte)((bits & 0xFD) | (code & 2));
                _memory.WriteU8(color + 3, bits);
            }
        }

        int FirstOfEntry(int number)
        {
            for (int entry = 0; entry < EntryCount; entry++)
            {
                if (_memory.ReadU8(Entries + (uint)entry * 4) == number)
                    return EntryFirst(entry);
            }

            count = 0;
            return 0;
        }
    }

    private void ChangeColor(uint at, int operation, int value) =>
        _memory.WriteU8(at, Math.Clamp((int)Operate(_memory.ReadU8(at), operation, value), 0, 0xFF));

    /// <summary>rgb2_set: one operation per channel, on the corners it does not skip.</summary>
    private void SetCornerColors(ushort[] w, int flags)
    {
        int id = w[1] & 0xFF, operations = w[2], bytes = w[3], used = 0;
        if ((flags & 0x40) != 0)
            id = Variable(id);
        var channels = new (int Operation, int Value)[3];
        for (int channel = 0; channel < 3; channel++)
        {
            int operation = (operations >> (5 * channel)) & 0x1F;
            // The command has a fourth word only when something reads it.
            if (channel == 2 && used == 2 && ((operation & 0xF) != NoOperation || (operations & 0x8000) == 0))
                bytes = w[4];
            if ((operation & 0xF) == NoOperation)
            {
                channels[channel] = (NoOperation, 0);
                continue;
            }

            int value = bytes & 0xFF;
            bytes >>= 8;
            used++;
            channels[channel] = (operation & 0xF, (operation & 0x10) != 0 ? Variable(value) : value);
        }

        int codeOperation = NoOperation, code = 0;
        if ((operations & 0x8000) == 0)
        {
            codeOperation = bytes & 0xF;
            code = (bytes >> 5) & 3;
        }

        foreach (int primitive in Select((flags >> 4) & 3, id, w[1] >> 8))
        {
            for (int corner = 0; corner < 4; corner++)
            {
                if ((flags & (1 << corner)) != 0)
                    continue;
                uint color = PolygonOf(primitive) + 4 + (uint)corner * 0xC;
                for (uint channel = 0; channel < 3; channel++)
                    ChangeColor(color + channel, channels[channel].Operation, channels[channel].Value);
                byte bits = _memory.ReadU8(color + 3);
                _memory.WriteU8(color + 3, (bits & 0xFC) | (Operate(bits, codeOperation, code) & 3));
            }
        }
    }

    /// <summary>base_culX, base_culY, base_culZ and base_culP: one operation per corner, on one axis.</summary>
    private void MoveCorners(ushort[] w, int flags, uint axis)
    {
        int id = w[1] & 0xFF;
        if ((flags & 4) != 0)
            id = Variable(id);
        var values = new short[4];
        for (int corner = 0; corner < 4; corner++)
            values[corner] = Value(w[3 + corner], (flags & (0x10 << corner)) != 0);
        foreach (int primitive in Select(flags & 3, id, (sbyte)(w[1] >> 8)))
        {
            for (int corner = 0; corner < 4; corner++)
            {
                uint at = Vertices + (uint)primitive * VertexStride + (uint)corner * 8 + axis;
                _memory.WriteU16(at, Operate(_memory.ReadS16(at), (w[2] >> (4 * corner)) & 0xF, values[corner]));
            }
        }
    }

    private void SetUv(ushort[] w, int flags)
    {
        int id = w[1] & 0xFF;
        if ((flags & 0x40) != 0)
            id = Variable(id);
        foreach (int primitive in Select((flags >> 4) & 3, id, (sbyte)(w[1] >> 8)))
        {
            for (int corner = 0; corner < 4; corner++)
            {
                uint at = PolygonOf(primitive) + 0xC + (uint)corner * 0xC;
                _memory.WriteU16(at, Operate(_memory.ReadS16(at), flags & 0xF, (short)w[2 + corner]));
            }
        }
    }

    /// <summary>xy0123_set: eight operations on the corners on the screen.</summary>
    private void SetScreenCorners(ushort[] w, int flags)
    {
        var operations = new int[8];
        var values = new short[8];
        int next = 5;
        bool setsAll = true;
        for (int i = 0; i < 8; i++)
        {
            int field = (w[2 + i / 3] >> (5 * (i % 3))) & 0x1F;
            operations[i] = field & 0xF;
            if (operations[i] != NoOperation)
                values[i] = Value(w[next++], (field & 0x10) != 0);
            setsAll &= operations[i] == 0;
        }

        foreach (int primitive in Select((flags >> 4) & 3, w[1] & 0xFF, (sbyte)(w[1] >> 8)))
        {
            if (setsAll)
                _places[primitive] = _places[primitive] with { World = null, FixedCorners = 0 };
            else if (_places[primitive].World is not null)
                _places[primitive] = _places[primitive] with { FixedCorners = _places[primitive].FixedCorners | FixedCorners(primitive) };
            for (int i = 0; i < 8; i++)
            {
                uint at = PolygonOf(primitive) + 8 + (uint)(i / 2) * 0xC + (uint)(i % 2) * 2;
                _memory.WriteU16(at, Operate(_memory.ReadS16(at), operations[i], values[i]));
            }
        }

        // A corner is on the screen when both its values are set; the others are only moved from where the world puts them.
        int FixedCorners(int primitive)
        {
            int corners = 0;
            for (int corner = 0; corner < 4; corner++)
            {
                (int x, int y) = (operations[corner * 2], operations[corner * 2 + 1]);
                if (x == 0 && y == 0)
                    corners |= 1 << corner;
                else if (x is not (1 or 2 or RandomOperation or NoOperation) || y is not (1 or 2 or RandomOperation or NoOperation))
                    WarnOnce($"The primitive {primitive} mixes a place in the world and a coordinate on the screen.");
            }

            return corners;
        }
    }

    /// <summary>ot_z_set: the place in the drawing order.</summary>
    private void SetDepth(ushort[] w, int flags)
    {
        short value = Value(w[2], (flags & 0x10) != 0);
        int operation = flags & 0xF;
        foreach (int primitive in Select((flags >> 5) & 3, w[1] & 0xFF, (sbyte)(w[1] >> 8)))
        {
            uint at = Depths + (uint)primitive * 2;
            if (operation == 0)
                _places[primitive] = _places[primitive] with { IsDepthKnown = true };
            else if (!_places[primitive].IsDepthKnown && operation is not (1 or 2 or NoOperation))
                WarnOnce($"The depth of the primitive {primitive} is changed by the operation {operation}, after its distance gave it.");
            _memory.WriteU16(at, Operate(_memory.ReadS16(at), operation, value));
        }
    }

    /// <summary>x_add_set: shares a length between parts put end to end; what a part cannot take goes to the next one.</summary>
    private void AddLength(ushort[] w, int flags)
    {
        int first = (sbyte)flags, count = w[1] & 0xFF;
        short limit = (short)w[2];
        if ((flags & 0x80) != 0)
        {
            limit = Variable(limit);
            first = flags & 0x7F;
        }

        short rest = (short)(Variable((w[1] >> 8) & 0xF) - Variable(w[1] >> 12));
        bool grows = rest >= 1;
        if (grows && limit < rest)
            rest = limit;
        for (int i = 0; i < count; i++)
        {
            uint part = (uint)(grows ? first + i : first + count - 1 - i) * 2;
            short length = (short)(_memory.ReadS16(LengthAdded + part) + rest), maximum = _memory.ReadS16(LengthMaximum + part);
            short left = 0;
            if (rest < 0)
            {
                if (length < 0)
                    (left, length) = (length, 0);
            }
            else if (maximum < length)
            {
                (left, length) = ((short)(length - maximum), maximum);
            }

            _memory.WriteU16(LengthAdded + part, length);
            rest = left;
        }
    }

    private void SetMaximumLength(ushort[] w, int flags)
    {
        int first = (sbyte)flags, count = w[1] & 0xFF, operation = w[1] >> 8;
        short value = (short)w[2];
        if ((operation & 0x10) != 0)
        {
            operation &= 0xF;
            value = Variable(value);
        }

        for (int i = first; i < first + count; i++)
        {
            uint at = LengthMaximum + (uint)i * 2;
            short result = operation == CopyOperation
                ? _memory.ReadS16(LengthMaximum + (uint)(value * 2)) : Operate(_memory.ReadS16(at), operation, value);
            _memory.WriteU16(at, Math.Max((int)result, 0));
        }
    }

    private void SumLengths(ushort[] w, int flags)
    {
        int first = (sbyte)flags, sum = 0;
        for (int i = first; i < first + (w[1] & 0xFF); i++)
            sum += _memory.ReadU16(LengthAdded + (uint)i * 2);
        WriteVariable((sbyte)(w[1] >> 8), sum);
    }

    /// <summary>parts_link: puts parts end to end: each one starts at the right edge of the entry before it.</summary>
    private void LinkParts(uint at, ushort[] w, int flags)
    {
        int part = w[1] & 0xFF, left = (sbyte)(w[1] >> 8);
        for (int entry = 0, looked = 0; ; looked++)
        {
            if (looked > EntryCount * EntryCount)
                throw Unsupported(at, "a part to link does not exist");
            if (entry >= EntryCount)
                entry = 0;
            if (EntryGroup(entry) != flags || EntryPart(entry) != part)
            {
                entry++;
                continue;
            }

            int first = EntryFirst(entry), size = EntrySize(entry);
            if (part != 0)
                SetX(first, size, 0, _memory.ReadS16(Vertices + (uint)EntryFirst(part - 1) * VertexStride + 24));
            SetX(first, size, 16, _memory.ReadS16(Vertices + (uint)first * VertexStride + 8) + _memory.ReadS16(LengthAdded + (uint)entry * 2));
            part = entry + 1;
            if (left == 1)
                return;
            left--;
            entry = 1;
        }

        // Two corners share a side: 0 and 1 on the left, 2 and 3 on the right.
        void SetX(int first, int size, uint corner, int x)
        {
            for (int i = 0; i < size; i++)
            {
                uint vertex = Vertices + (uint)(first + i) * VertexStride + corner;
                _memory.WriteU16(vertex, x);
                _memory.WriteU16(vertex + 8, x);
            }
        }
    }

    /// <summary>colrol_set: turns a range of colours of a palette.</summary>
    private void RollPalette(ushort[] w, int flags)
    {
        int slot = flags & 3;
        uint request = PaletteRequests + (uint)slot * PaletteRequestSize;
        if ((flags & 0x80) != 0)
        {
            _memory.WriteU32(request, HeaderSlot((short)w[1]));
            for (uint i = 0; i < 4; i++)
                _memory.WriteU16(request + 4 + i * 2, w[3 + i]);
            return;
        }

        RecordRoll(request);
        if ((flags & 0x70) == 0)
            return;
        int options = _memory.ReadU8(request + 0xB);
        if ((options & 0x70) == 0)
        {
            options |= flags & 0x70;
            _memory.WriteU8(request + 8, _memory.ReadU8(request + 8) - 1);
        }

        _memory.WriteU8(request + 0xB, options - 0x10);
    }

    private void RecordRoll(uint request)
    {
        int first = _memory.ReadU8(request + 9), last = _memory.ReadU8(request + 10), count = last - first + 1;
        if (count <= 0)
            return;
        uint source = _memory.ReadU32(request);
        int phase = _memory.ReadU8(request + 8), options = _memory.ReadU8(request + 0xB);
        var colors = new ushort[16];
        for (int i = 0; i < colors.Length; i++)
        {
            bool turns = i >= first && i <= last;
            ushort color = _memory.ReadU16(source + (uint)(turns ? first + (phase + i - first) % count : i) * 2);
            if (turns && (options & 0x80) != 0)
                color |= 0x8000;
            if (turns && (options & 1) != 0)
                color &= 0x7FFF;
            colors[i] = color;
        }

        _step.PaletteRolls.Add(new ScenePaletteRoll(_memory.ReadS16(request + 4), _memory.ReadS16(request + 6), colors));
    }

    /// <summary>Two palettes of the effects turn during every scene.</summary>
    private void RollFixedPalettes()
    {
        const uint second = FixedPaletteRequests + PaletteRequestSize;
        RecordRoll(FixedPaletteRequests);
        int count = (byte)(_memory.ReadU8(FixedPaletteRequests + 8) - 1);
        _memory.WriteU8(FixedPaletteRequests + 8, count);
        RecordRoll(second);
        if ((count & 1) != 0)
            _memory.WriteU8(second + 8, _memory.ReadU8(second + 8) + 1);
    }

    /// <summary>ch_eff_set: plays a list of pictures on some primitives.</summary>
    private void StartPicture(ushort[] w, int flags)
    {
        if ((flags & 0x80) != 0)
        {
            StepPictures();
            return;
        }

        int options = w[2], primitive = w[1] & 0xFF, list = w[1] >> 8;
        if ((options & 0x800) != 0)
            primitive = (ushort)Variable(primitive);
        switch (flags & 3)
        {
            case 1:
                primitive = EntryFirst(primitive);
                break;
            case 2:
                int entry = FindGroup(primitive);
                primitive = entry < 0 ? primitive : EntryFirst(entry);
                break;
        }

        int slot = ((options >> 8) & 7) - 1;
        if (slot < 0)
        {
            slot = FirstFreePicture;
            while (slot < StreamCount && _memory.ReadU32(PictureSlots + (uint)slot * 4) != 0)
                slot++;
            if (slot == StreamCount)
                slot = FirstFreePicture;
        }

        uint at = (uint)slot * 4, pictures = HeaderSlot(list);
        _memory.WriteU32(PictureCurrents + at, pictures);
        _memory.WriteU32(PictureStarts + at, pictures);
        _memory.WriteU8(PictureDelays + (uint)slot, options & 0xFF);
        _memory.WriteU32(PictureSlots + at,
            (uint)((primitive & 0xFF) * 0x100 + list * 0x10000 + 1) + ((uint)((w[0] >> 11) & 0xF) + (uint)(flags & 4) * 0x20) * 0x1000000);
        _memory.WriteU32(PicturePlaces + at, w[3] | (uint)w[4] << 16);
    }

    /// <summary>
    /// The state of a slot: a delay, the first primitive, the list, then flags: 0x80 to start again, skipping some pictures,
    /// and 0x40 when the last picture is shown.
    /// </summary>
    private void StepPictures()
    {
        for (uint slot = 0; slot < StreamCount; slot++)
        {
            uint at = slot * 4, state = _memory.ReadU32(PictureSlots + at);
            if (state == 0)
                continue;

            state--;
            uint picture = _memory.ReadU32(PictureCurrents + at);
            if ((state & 0xFF) == 0)
            {
                if ((state & 0x40000000) != 0)
                {
                    if ((state & 0x80000000) == 0)
                    {
                        _memory.WriteU32(PictureSlots + at, 0);
                        continue;
                    }

                    picture = _memory.ReadU32(PictureStarts + at);
                    for (uint skipped = (state >> 24) & 0xF; skipped != 0; skipped--)
                        picture += 4 + _memory.ReadU8(picture) * 10u;
                    state &= 0xBFFFFFFF;
                }

                ushort header = _memory.ReadU16(picture);
                byte delay = _memory.ReadU8(picture + 2);
                picture += 4;
                uint place = _memory.ReadU32(PicturePlaces + at);
                int vertex = (int)(state >> 8) & 0xFF, polygon = vertex;
                for (int i = 0; i < (header & 0xFF); i++, picture += 10, vertex++, polygon++)
                    ShowSprite(picture, vertex, polygon, place);
                state |= (uint)(_memory.ReadU8(PictureDelays + slot) + delay) | (uint)((header >> 8) & 0x80) << 23;
            }

            _memory.WriteU32(PictureCurrents + at, picture);
            _memory.WriteU32(PictureSlots + at, state);
        }
    }

    /// <summary>A sprite of ten bytes: palette and mirrors, corner, size, texture corner, texture size.</summary>
    private void ShowSprite(uint sprite, int vertex, int polygon, uint place)
    {
        ushort options = _memory.ReadU16(sprite);
        uint corners = Vertices + (uint)vertex * VertexStride, colors = PolygonOf(polygon);
        _memory.WriteU16(colors + 0xE, (int)(place >> 16) + (options & 0x1F));
        int left = (sbyte)_memory.ReadU8(sprite + 2), top = (sbyte)_memory.ReadU8(sprite + 3);
        int right = left + _memory.ReadU8(sprite + 4), bottom = top + _memory.ReadU8(sprite + 5);
        if ((options & 0x400) != 0)
            (left, right) = (right, left);
        if ((options & 0x800) != 0)
            (top, bottom) = (bottom, top);
        for (uint corner = 0; corner < 4; corner++)
            _memory.WritePoint(corners + corner * 8, new ScenePoint((corner & 1) == 0 ? left : right, corner < 2 ? top : bottom, 0));

        int u = _memory.ReadU8(sprite + 6) + (int)(place & 0xFF), v = _memory.ReadU8(sprite + 7) + (int)((place >> 8) & 0xFF);
        int uEnd = u + _memory.ReadU8(sprite + 8), vEnd = v + _memory.ReadU8(sprite + 9);
        WriteUv(colors, 0, u, v);
        WriteUv(colors, 1, uEnd, v);
        WriteUv(colors, 2, u, vEnd);
        WriteUv(colors, 3, uEnd, vEnd);
    }
}
