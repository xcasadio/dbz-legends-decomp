using CasaEngine.Framework.Rendering.Models;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DbzLegendsConverter;

/// <summary>
/// The meshes of a battle arena, in CasaEngine axes: one game unit is one world unit, and the game's (x, y, z) becomes
/// (x, -y, -z), a plain rotation, so nothing is mirrored.
/// </summary>
public static class BattleArenaModels
{
    // 8 segments per view: the radius varies by less than 0.05 % between two vertices.
    private const int SegmentsPerView = 8;

    /// <summary>World units covered by the ground picture. The game stretches texels 0 to 31 over a cell of 256 units.</summary>
    public static float GroundPictureSize(VsExeConstants constants, int texels)
        => (float)constants.GroundCellSize / constants.GroundCellLastTexel * texels;

    /// <summary>Times the pair of views goes around the arena.</summary>
    /// <remarks>
    /// The strip scrolls by one unit for two angle units (DrawStageBackdropStrip @ 0x80041D20) and repeats after
    /// <see cref="VsExeConstants.BackdropScrollMask"/> + 1, a whole strip of 4 pairs: two strips per turn.
    /// </remarks>
    public static int BackdropPairsPerTurn(VsExeConstants constants)
        => VsExeConstants.AngleUnitsPerTurn / 2 / (constants.BackdropScrollMask + 1) * constants.BackdropPanelCount / 2;

    /// <summary>The backdrop as it stands on the ground.</summary>
    /// <remarks>
    /// The game's strip has its foot below the ground and is drawn over the ground. Bringing it closer to the eye of the
    /// opening shot, until its foot touches the ground, gives the same picture straight ahead without anything below the
    /// ground.
    /// </remarks>
    public static (float Radius, float Top) BackdropPlacement(VsExeConstants constants)
    {
        // The game's y axis points down.
        float scale = constants.BackdropScale / 4096f;
        float top = -constants.BackdropTop * scale;
        float bottom = -constants.BackdropBottom * scale;

        // DrawStageBackdropStrip @ 0x80041D20 turns the strip toward the camera around the point (0, 0, distance - T.z)
        // (0x80041F08..0x80041F3C), where T is the translation of the view: T.z = distance + height of the focus x sin(pitch).
        float origin = -(float)(BattleArenaCamera.FocusHeight(constants) * Math.Sin(BattleArenaCamera.Pitch(constants)));
        float stripDistance = origin + constants.BackdropDistance;

        float eyeHeight = BattleArenaCamera.EyeHeight(constants);
        float eyeRadius = BattleArenaCamera.Radius(constants);
        float closer = eyeHeight / (eyeHeight - bottom);
        return ((eyeRadius + stripDistance) * closer - eyeRadius, eyeHeight - (eyeHeight - top) * closer);
    }

    /// <summary>A square at height 0, centred on the arena, which repeats the picture from the origin.</summary>
    public static StaticModel Ground(VsExeConstants constants, int pictureTexels, string name, Guid materialId)
    {
        float edge = MathF.Abs(constants.GroundEdge);
        float pictureSize = GroundPictureSize(constants, pictureTexels);
        VertexPositionNormalTexture Vertex(float x, float z)
            => new(new Vector3(x, 0, z), Vector3.UnitY, new Vector2(x, -z) / pictureSize);

        return Model(name, materialId,
            [Vertex(-edge, -edge), Vertex(edge, -edge), Vertex(-edge, edge), Vertex(edge, edge)],
            [0, 1, 2, 2, 1, 3]);
    }

    /// <summary>
    /// A cylinder around the arena, seen from the inside. The first view starts straight ahead of a camera that looks
    /// down -Z and goes to its right.
    /// </summary>
    /// <remarks>
    /// The game stretches the rows 0 to 126 between the foot and the top. The last row, which it never draws, is added
    /// under the ground: the others stay where they are.
    /// </remarks>
    public static StaticModel Backdrop(VsExeConstants constants, string name, Guid materialId)
    {
        int pairs = BackdropPairsPerTurn(constants);
        int segments = pairs * 2 * SegmentsPerView;
        (float radius, float top) = BackdropPlacement(constants);
        float bottom = -top / constants.BackdropLastTexel;

        var vertices = new VertexPositionNormalTexture[(segments + 1) * 2];
        var indices = new uint[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            // The last pair of vertices takes the exact position of the first: no gap at the seam.
            (float sin, float cos) = MathF.SinCos(MathHelper.TwoPi * (i % segments) / segments);
            var outward = new Vector3(sin, 0, -cos);
            float u = (float)pairs * i / segments;
            vertices[i * 2] = new(outward * radius + Vector3.UnitY * top, -outward, new Vector2(u, 0));
            vertices[i * 2 + 1] = new(outward * radius + Vector3.UnitY * bottom, -outward, new Vector2(u, 1));
        }

        for (uint i = 0; i < segments; i++)
        {
            uint topLeft = i * 2, bottomLeft = topLeft + 1, topRight = topLeft + 2, bottomRight = topLeft + 3;
            uint[] quad = [topLeft, topRight, bottomLeft, bottomLeft, topRight, bottomRight];
            quad.CopyTo(indices, i * 6);
        }

        return Model(name, materialId, vertices, indices);
    }

    private static StaticModel Model(string name, Guid materialId, VertexPositionNormalTexture[] vertices, uint[] indices)
    {
        var mesh = new StaticModelMesh { Name = name, MaterialAssetId = materialId };
        mesh.SetData(vertices, indices);
        var model = new StaticModel { Name = name, RootNode = new StaticModelNode { Name = name, MeshIndex = 0 } };
        model.Meshes.Add(mesh);
        return model;
    }
}
