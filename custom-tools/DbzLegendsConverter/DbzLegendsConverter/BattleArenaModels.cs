using CasaEngine.Framework.Rendering.Models;
using DbzLegendsGame.Battle;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace DbzLegendsConverter;

/// <summary>
/// The meshes of a battle arena, in CasaEngine axes: one game unit is one world unit, and the game's (x, y, z) becomes
/// (x, -y, -z), a plain rotation, so nothing is mirrored.
/// </summary>
public static class BattleArenaModels
{
    /// <summary>The side of the picture of the ground.</summary>
    public const int GroundPictureTexels = 64;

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

    /// <summary>From the point the camera looks at to the backdrop, along the ground.</summary>
    /// <remarks>
    /// DrawStageBackdropStrip @ 0x80041D20 turns the strip toward the camera around the point (0, 0, distance - T.z)
    /// (0x80041F08..0x80041F3C), where T is the translation of the view: T.z = distance + height of the focus x sin(pitch).
    /// The value of the opening shot is kept for the whole battle (design of add-battle-flight, decision 8).
    /// </remarks>
    public static float BackdropDistance(VsExeConstants constants)
    {
        BattleArenaShot opening = BattleArenaCamera.Opening(constants);
        return constants.BackdropDistance - (float)(opening.FocusHeight * Math.Sin(opening.Pitch));
    }

    /// <summary>Half the side of the ground.</summary>
    /// <remarks>
    /// The ground follows the point the camera looks at, by whole pictures (<see cref="ArenaScript.GroundPlace"/>). It is wide
    /// enough for every camera to see it up to the foot of the backdrop, and not so wide that a high camera sees it above the
    /// mountains (design of add-battle-arena-conversion, decision 3).
    /// </remarks>
    public static float GroundEdge(VsExeConstants constants) => 2 * BackdropDistance(constants);

    /// <summary>A square at height 0, centred on the arena, which repeats the picture from the origin.</summary>
    public static StaticModel Ground(VsExeConstants constants, int pictureTexels, string name, Guid materialId)
    {
        float edge = GroundEdge(constants);
        float pictureSize = GroundPictureSize(constants, pictureTexels);
        VertexPositionNormalTexture Vertex(float x, float z)
            => new(new Vector3(x, 0, z), Vector3.UnitY, new Vector2(x, -z) / pictureSize);

        return Model(name, materialId,
            [Vertex(-edge, -edge), Vertex(edge, -edge), Vertex(-edge, edge), Vertex(edge, edge)],
            [0, 1, 2, 2, 1, 3]);
    }

    /// <summary>
    /// An upright panel seen from +Z, centred on the point under it. The middle of the pictures is at the start of a first view.
    /// </summary>
    /// <remarks>
    /// Its foot is under the ground, as in the game, which draws it over the ground. The game stretches the rows 0 to 126 over
    /// the height and never draws the last one.
    /// </remarks>
    public static StaticModel Backdrop(VsExeConstants constants, int pictureRows, string name, Guid materialId)
    {
        // The y axis of the game points down.
        float scale = constants.BackdropScale / 4096f;
        float top = -constants.BackdropTop * scale, bottom = -constants.BackdropBottom * scale;
        float half = constants.BackdropPanelWidth * constants.BackdropPanelCount * scale / 2;
        // Two views are one picture.
        float repeats = constants.BackdropPanelCount / 4f;
        float lastRow = (float)constants.BackdropLastTexel / pictureRows;
        VertexPositionNormalTexture Vertex(int side, float y, float v)
            => new(new Vector3(side * half, y, 0), Vector3.UnitZ, new Vector2(side * repeats, v));

        return Model(name, materialId,
            [Vertex(-1, top, 0), Vertex(1, top, 0), Vertex(-1, bottom, lastRow), Vertex(1, bottom, lastRow)],
            [0, 1, 2, 2, 1, 3]);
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
