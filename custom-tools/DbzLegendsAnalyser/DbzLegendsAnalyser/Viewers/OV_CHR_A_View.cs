using PsxTools;
using System;
using System.IO;

namespace DbzLegendsAnalyser.Viewers
{
    /// <summary>
    /// Viewer for CHR_DATA\OV_CHR_A.B — the pictures of the display of a battle, with each of their palettes.
    /// </summary>
    public class OV_CHR_A_View : ImageAnalyserView
    {
        protected override void LoadImages(string filePath)
        {
            BattleHudImages images = BattleHudImageLoader.Read(File.ReadAllBytes(filePath), Path.GetFileName(filePath));

            foreach (BattleHudPicture picture in Enum.GetValues<BattleHudPicture>())
            {
                for (int palette = 0; palette < BattleHudImages.PaletteCount(picture); palette++)
                    Images.Add(($"{picture} pal{palette}", PsxTextureFactory.CreateTexture(GraphicsDevice, images.Decode(picture, palette))));
            }
        }
    }
}
