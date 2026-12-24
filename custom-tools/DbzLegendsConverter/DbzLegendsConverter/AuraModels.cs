using System.Buffers.Binary;
using CasaEngine.Framework.Rendering.Models;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>One of the three models of the aura of VS.EXE, y down, with the front at +z.</summary>
/// <param name="Faces">Four vertex numbers each. A triangle has only three, and its fourth one is not used.</param>
public sealed record AuraModel(string Name, IReadOnlyList<GamePoint> Vertices, IReadOnlyList<AuraFace> Faces);

public readonly record struct AuraFace(int A, int B, int C, int D, bool IsTriangle);

/// <summary>What the converter reads for the aura: UpdateFighterAura @ 0x800340A8 draws it.</summary>
/// <param name="Motion">The form of a fighter that moves, along the movement.</param>
/// <param name="Trail">Four crossed blades behind that form.</param>
/// <param name="Upright">The form of a fighter that stays.</param>
/// <param name="Pictures">The picture of the aura in each of its colours.</param>
/// <param name="TrailShades">The brightness of the vertices of a front face of the trail; the back faces go from B and D to black.</param>
public sealed record AuraSource(
    AuraModel Motion, AuraModel Trail, AuraModel Upright, IReadOnlyList<PsxImageDecoder.RgbaImage> Pictures, IReadOnlyList<float> TrailShades)
{
    public const int PictureSize = 64;

    private const uint TrailAddress = 0x80080B88, MotionAddress = 0x80080E98, UprightAddress = 0x800811A8;
    private const int TrailFaceCount = 8, FormFaceCount = 40;
    private const uint PictureAddress = 0x80081828, PalettesAddress = 0x80081910;
    private const int ColorCount = 16;

    /// <exception cref="InvalidDataException">VS.EXE is not the expected one; the message names the model or the picture.</exception>
    public static AuraSource Read(string vsExePath, KiAttackConstants constants)
    {
        ArgumentNullException.ThrowIfNull(constants);
        PsxExecutable executable = PsxExecutable.Open(vsExePath);
        float front = constants.TrailFrontColor;
        return new AuraSource(
            ReadModel(vsExePath, executable, "aura-motion", MotionAddress, FormFaceCount),
            ReadModel(vsExePath, executable, "aura-trail", TrailAddress, TrailFaceCount),
            ReadModel(vsExePath, executable, "aura-upright", UprightAddress, FormFaceCount),
            ReadPictures(vsExePath, executable),
            [1, constants.TrailMiddleColor / front, constants.TrailFrontEdgeColor / front, constants.TrailMiddleEdgeColor / front]);
    }

    /// <summary>The number of faces, then the addresses of the vertices and of the faces.</summary>
    private static AuraModel ReadModel(string vsExePath, PsxExecutable executable, string name, uint address, int expectedFaces)
    {
        uint[] header = executable.ReadWords(name, address, 3);
        if (header[0] != expectedFaces)
            throw new InvalidDataException($"'{vsExePath}': '{name}' at 0x{address:X8} has {header[0]} faces, expected {expectedFaces}.");

        const int faceSize = 5, vertexSize = 3;
        short[] numbers = executable.File.ReadInt16s(header[2], expectedFaces * faceSize, name);
        var faces = new AuraFace[expectedFaces];
        for (int i = 0; i < faces.Length; i++)
        {
            Span<short> face = numbers.AsSpan(i * faceSize, faceSize);
            if (face[..4].ContainsAnyExceptInRange((short)0, byte.MaxValue) || face[4] is not (0 or 1))
                throw new InvalidDataException($"'{vsExePath}': '{name}' has a face {i} that is not one at 0x{header[2]:X8}.");
            faces[i] = new AuraFace(face[0], face[1], face[2], face[3], face[4] == 1);
        }

        int vertexCount = faces.Max(face => Math.Max(Math.Max(face.A, face.B), Math.Max(face.C, face.D))) + 1;
        short[] places = executable.File.ReadInt16s(header[1], vertexCount * vertexSize, name);
        GamePoint[] vertices = Enumerable.Range(0, vertexCount)
            .Select(i => new GamePoint(places[i * vertexSize], places[i * vertexSize + 1], places[i * vertexSize + 2])).ToArray();
        return new AuraModel(name, vertices, faces);
    }

    /// <summary>One picture at 4 bits per pixel, with 10 palettes. It is added to what is behind, so its black shows nothing.</summary>
    private static PsxImageDecoder.RgbaImage[] ReadPictures(string vsExePath, PsxExecutable executable)
    {
        const string name = "aura picture";
        byte[] packed = LzssDecompressor.Decompress(executable.ReadBytes(name, PictureAddress, (int)(PalettesAddress - PictureAddress)).ToArray());
        if (packed.Length * 2 != PictureSize * PictureSize)
            throw new InvalidDataException($"'{vsExePath}': the {name} at 0x{PictureAddress:X8} has {packed.Length * 2} pixels.");

        ReadOnlySpan<byte> palettes = executable.ReadBytes(name, PalettesAddress, KiAttackConstants.AuraColorCount * ColorCount * sizeof(ushort));
        var colors = new ushort[KiAttackConstants.AuraColorCount * ColorCount];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = BinaryPrimitives.ReadUInt16LittleEndian(palettes[(i * sizeof(ushort))..]);

        var clut = new PsxImageDecoder.PsxClut(colors, ColorCount);
        return Enumerable.Range(0, KiAttackConstants.AuraColorCount).Select(palette => PsxImageDecoder.DecodeToRgba(
            packed, new PsxImageDecoder.PsxImageLayout(PictureSize / 4, PictureSize),
            new PsxImageDecoder.PsxImageFormat(PsxImageDecoder.PsxPixelMode.Bpp4, Index0Transparent: false), clut, palette)).ToArray();
    }
}

/// <summary>
/// The meshes of the aura, in CasaEngine axes. The forms that lie point to the front of their entity, -Z; the upright one goes
/// up. Their origin is the centre of the aura.
/// </summary>
public static class AuraModels
{
    public static StaticModel Motion(AuraSource source, Guid materialId) => Form(source.Motion, Lying, materialId, _ => Color.White);

    /// <summary>The game darkens the front tip of the upright form, which is at its foot.</summary>
    public static StaticModel Upright(AuraSource source, Guid materialId)
    {
        const int facesPerBlade = 4;
        return Form(source.Upright, Standing, materialId, corner => corner.Face % facesPerBlade == 0 && corner.Vertex == 1 ? Color.Black : Color.White);
    }

    /// <summary>The trail has one colour of the picture, that of its first texel, and fades out by its vertices.</summary>
    public static StaticModel Trail(AuraSource source, Guid materialId)
    {
        IReadOnlyList<float> shades = source.TrailShades;
        return Build(source.Trail, Lying, materialId,
            _ => Texel(0, 0),
            corner =>
            {
                bool isBack = corner.Face % 2 == 1;
                float shade = (isBack, corner.Vertex) switch
                {
                    (false, _) => shades[corner.Vertex],
                    (true, 0) => shades[1],
                    (true, 2) => shades[3],
                    _ => 0,
                };
                return new Color(shade, shade, shade);
            });
    }

    /// <summary>The game stretches the texels 0 to 63 over each face.</summary>
    private static StaticModel Form(AuraModel model, Func<GamePoint, Vector3> place, Guid materialId, Func<(int Face, int Vertex), Color> color)
    {
        const int last = AuraSource.PictureSize - 1;
        return Build(model, place, materialId, vertex => Texel(vertex % 2 * last, vertex / 2 * last), color);
    }

    private static StaticModel Build(
        AuraModel model, Func<GamePoint, Vector3> place, Guid materialId, Func<int, Vector2> texture, Func<(int Face, int Vertex), Color> color)
    {
        var vertices = new List<VertexPositionNormalTexture>();
        var colors = new List<Color>();
        var indices = new List<uint>();
        for (int i = 0; i < model.Faces.Count; i++)
        {
            AuraFace face = model.Faces[i];
            uint first = (uint)vertices.Count;
            int[] corners = face.IsTriangle ? [face.A, face.B, face.C] : [face.A, face.B, face.C, face.D];
            for (int vertex = 0; vertex < corners.Length; vertex++)
            {
                // The light does not change the aura: any normal is right.
                vertices.Add(new VertexPositionNormalTexture(place(model.Vertices[corners[vertex]]), Vector3.UnitY, texture(vertex)));
                colors.Add(color((i, vertex)));
            }

            // The point of a blade is a quadrilateral with two vertices at the same place: its first half is empty.
            if (face.A != face.B)
                indices.AddRange([first, first + 1, first + 2]);
            if (!face.IsTriangle)
                indices.AddRange([first + 2, first + 1, first + 3]);
        }

        var mesh = new StaticModelMesh { Name = model.Name, MaterialAssetId = materialId };
        mesh.SetData(vertices.ToArray(), indices.ToArray());
        mesh.SetColors(colors.ToArray());
        var result = new StaticModel { Name = model.Name, RootNode = new StaticModelNode { Name = model.Name, MeshIndex = 0 } };
        result.Meshes.Add(mesh);
        return result;
    }

    private static Vector2 Texel(int x, int y) => new Vector2(x + 0.5f, y + 0.5f) / AuraSource.PictureSize;

    private static Vector3 Lying(GamePoint point) => new(point.X, -point.Y, -point.Z);

    /// <summary>The game turns this form by a quarter of a turn around x when it draws it.</summary>
    private static Vector3 Standing(GamePoint point) => new(point.X, -point.Z, point.Y);
}
