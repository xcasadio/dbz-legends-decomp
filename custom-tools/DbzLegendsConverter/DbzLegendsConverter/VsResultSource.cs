using Microsoft.Xna.Framework;
using PsxTools;

namespace DbzLegendsConverter;

/// <summary>The images and the sprites of the screen that names the winner of a VS battle, from SUB\VSEXT.B.</summary>
/// <remarks>The console shows the whole picture 7 texels to the left, with a black strip on the right. It fills the screen here.</remarks>
public sealed class VsResultSource
{
    public const string BackgroundImage = "vs-result-background-sheet";
    public const string LettersImage = "vs-result-letters-sheet";

    public const string Player1Sprite = "vs-result-1p";
    public const string Player2Sprite = "vs-result-2p";
    public const string ComSprite = "vs-result-com";
    public const string WinSprite = "vs-result-win";

    private VsResultSource(ResultScreenPictures pictures)
    {
        Images = [new OptionsImage(BackgroundImage, pictures.Background), new OptionsImage(LettersImage, pictures.Letters)];
        Sprites =
        [
            new OptionsSprite("vs-result-background", BackgroundImage, new Rectangle(0, 0, pictures.Background.Width, pictures.Background.Height), Point.Zero),
            Word(Player1Sprite, pictures.Player1),
            Word(Player2Sprite, pictures.Player2),
            Word(ComSprite, pictures.Com),
            Word(WinSprite, pictures.Win),
        ];
    }

    public IReadOnlyList<OptionsImage> Images { get; }

    /// <summary>The position of a word is where it stays once it has appeared.</summary>
    public IReadOnlyList<OptionsSprite> Sprites { get; }

    /// <exception cref="InvalidDataException">The file does not have the expected layout; the message says where.</exception>
    public static VsResultSource Read(string vsExtBPath)
        => new(ResultScreenLoader.Load(File.ReadAllBytes(vsExtBPath), ConverterInputs.VsExtB));

    private static OptionsSprite Word(string name, SpriteGroupPart group)
        => new(name, LettersImage, new Rectangle(group.U, group.V, group.Width, group.Height), new Point(group.LocalX, group.LocalY));
}
