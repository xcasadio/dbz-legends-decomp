using PsxTools;
using System.IO;

namespace DbzLegendsAnalyser.Viewers
{
    /// <summary>Viewer for CHR_DATA\FACE.B — character face portraits.</summary>
    public class FACE_B_View : ImageAnalyserView
    {
        protected override void LoadImages(string filePath)
        {
            byte[] file = File.ReadAllBytes(filePath);
            string fileName = Path.GetFileName(filePath);

            for (int character = 1; character <= FaceLoader.FaceCount; character++)
            {
                for (int drawing = 0; drawing < FaceLoader.DrawingCount; drawing++)
                {
                    PsxImageDecoder.RgbaImage image = FaceLoader.Decode(file, character, (FaceDrawing)drawing, fileName);
                    Images.Add(($"Sec{character - 1}_img{drawing}", PsxTextureFactory.CreateTexture(GraphicsDevice, image)));
                }
            }
        }
    }
}
