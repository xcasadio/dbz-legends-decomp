using System.Security.Cryptography;
using CasaEngine.Framework.Application;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Assets.Data;
using CasaEngine.Framework.Assets.Sprites;
using DbzLegendsConverter;
using DbzLegendsGame.Battle;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;
using PsxTools;
using StbImageSharp;
using Xunit;

namespace DbzLegendsConverter.Tests;

/// <summary>The portraits, the pictures of the display and the documents of the rules, read back from the generated project.</summary>
public sealed class BattleHudProjectTests(ConvertedProject project) : IClassFixture<ConvertedProject>
{
    private T Read<T>(string path) where T : class
    {
        var assets = new AssetContentManager();
        BattleData.Register(assets.TypedDataSchemas);
        CasaEngine.Engine.Environment.EngineEnvironment.ProjectPath = project.Output;
        AssetCatalog.Load(Path.Combine(project.Output, "AssetInfos.json"));
        AssetLoaderRegistry.RegisterLoaders(assets);
        return assets.LoadCopy<TypedDataAsset>(project.Files.Single(file => file.Value == path).Key).ReadData<T>();
    }

    private ImageResult Png(string name)
    {
        using FileStream stream = File.OpenRead(Path.Combine(project.Output, TitleScreenAssetWriter.ImagesDirectory, name + ".png"));
        return ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
    }

    /// <summary>The pixels of a sprite, from its own rectangle in the written sheet.</summary>
    private (int Width, int Height, byte[] Rgba) Pixels(ImageResult sheet, string sprite)
    {
        var data = new SpriteData();
        data.Load(project.Json(Path.Combine(TitleScreenAssetWriter.SpritesDirectory, sprite + ".sprite")));
        Rectangle place = data.PositionInTexture;
        Assert.True(new Rectangle(0, 0, sheet.Width, sheet.Height).Contains(place), $"{sprite} is out of its sheet.");
        var rgba = new byte[place.Width * place.Height * 4];
        for (int y = 0; y < place.Height; y++)
            sheet.Data.AsSpan(((place.Y + y) * sheet.Width + place.X) * 4, place.Width * 4).CopyTo(rgba.AsSpan(y * place.Width * 4));
        return (place.Width, place.Height, rgba);
    }

    // The hash comes from a decoder written apart, in Python, from the bytes of FACE.B.
    [Fact]
    public void The_114_portraits_are_those_of_the_file_in_the_order_of_the_characters()
    {
        ImageResult sheet = Png(BattleHudWriter.PortraitSheetName);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int count = 0;
        for (int character = 1; character <= BattleConfiguration.CharacterCount; character++)
        {
            foreach (FighterExpression expression in Enum.GetValues<FighterExpression>())
            {
                (int width, int height, byte[] rgba) = Pixels(sheet, FighterPortraits.SpriteName(character, expression));
                Assert.Equal((48, 48), (width, height));
                hash.AppendData(rgba);
                count++;
            }
        }

        Assert.Equal(114, count);
        Assert.Equal("169241362783D602A8DD78E73964C77CDA9ECF740B3C189F7D1D668F50ADCDC7", Convert.ToHexString(hash.GetHashAndReset()));
        Assert.Equal(114, project.Files.Values.Count(file => Path.GetFileName(file).StartsWith("face-", StringComparison.Ordinal) && file.EndsWith(".sprite", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("hud-panel-team1", 96, 24)]
    [InlineData("hud-panel-team2", 96, 24)]
    [InlineData("hud-connect-team1", 56, 16)]
    [InlineData("hud-connect-team2", 56, 16)]
    [InlineData("hud-health-bar", 8, 8)]
    [InlineData("hud-ki-bar", 8, 8)]
    [InlineData("hud-letter-h", 16, 16)]
    [InlineData("hud-letter-t", 16, 16)]
    [InlineData("hud-digit-0", 24, 32)]
    [InlineData("hud-digit-9", 24, 32)]
    [InlineData("hud-pause", 80, 24)]
    [InlineData("hud-gauge-frame-left", 80, 32)]
    [InlineData("hud-gauge-frame-right", 80, 32)]
    [InlineData("hud-gauge-full-team1-left", 80, 32)]
    [InlineData("hud-gauge-full-team2-right", 80, 32)]
    [InlineData("hud-gauge-team1", 128, 16)]
    [InlineData("hud-gauge-team2", 128, 16)]
    public void Each_part_of_the_display_is_a_sprite_with_its_size(string name, int width, int height)
    {
        (int actualWidth, int actualHeight, byte[] rgba) = Pixels(Png(BattleHudWriter.PictureSheetName), name);

        Assert.Equal((width, height), (actualWidth, actualHeight));
        Assert.Contains(rgba.Chunk(4), pixel => pixel[3] == 255);
    }

    [Fact]
    public void There_are_32_parts_and_none_is_only_in_the_sheet()
    {
        string[] sprites = project.Files.Values.Select(file => Path.GetFileNameWithoutExtension(file)).Where(name => name.StartsWith("hud-", StringComparison.Ordinal)).ToArray();

        Assert.Equal(32, sprites.Length);
        Assert.Equal(project.Hud.Pictures.Select(picture => picture.Name).Order(StringComparer.Ordinal), sprites.Order(StringComparer.Ordinal));
        Assert.All("hicone t".Replace(" ", ""), letter => Assert.Contains($"hud-letter-{letter}", sprites));
    }

    [Theory]
    [InlineData("hud-panel-team1", 2)]
    [InlineData("hud-connect-team1", 2)]
    [InlineData("hud-gauge-team1", 2)]
    [InlineData("hud-panel-team2", 0)]
    [InlineData("hud-connect-team2", 0)]
    [InlineData("hud-gauge-team2", 0)]
    public void The_first_team_is_blue_and_the_second_is_red(string name, int strongest)
    {
        byte[][] pixels = Pixels(Png(BattleHudWriter.PictureSheetName), name).Rgba.Chunk(4).Where(pixel => pixel[3] == 255).ToArray();
        long[] sums = Enumerable.Range(0, 3).Select(channel => pixels.Sum(pixel => (long)pixel[channel])).ToArray();

        Assert.Equal(strongest, Array.IndexOf(sums, sums.Max()));
    }

    // From the bytes of the file, without the converter's decoder.
    [Fact]
    public void The_colours_of_the_gauge_are_opaque_and_in_the_order_of_the_file()
    {
        ImageResult sheet = Png(BattleHudWriter.PictureSheetName);
        foreach ((string name, ReadOnlyMemory<byte> colors) in new[] { ("hud-gauge-team1", project.Hud.Constants.Team1Gradient), ("hud-gauge-team2", project.Hud.Constants.Team2Gradient) })
        {
            (int width, int height, byte[] rgba) = Pixels(sheet, name);
            for (int x = 0; x < width; x++)
            {
                int color = colors.Span[x * 2] | colors.Span[x * 2 + 1] << 8;
                int[] expected = [(color & 31) * 255 / 31, (color >> 5 & 31) * 255 / 31, (color >> 10 & 31) * 255 / 31, 255];
                foreach (int y in new[] { 0, height - 1 })
                {
                    byte[] pixel = rgba.AsSpan((y * width + x) * 4, 4).ToArray();
                    Assert.All(Enumerable.Range(0, 4), channel => Assert.InRange(pixel[channel], expected[channel] - 1, expected[channel] + 1));
                }
            }
        }
    }

    [Fact]
    public void The_documents_are_read_back_as_they_were_made()
    {
        double rate = project.Constants.FramesPerSecond;
        BattleRules expected = BattleRulesDataWriter.Rules(project.Hud.Constants, project.Flight.Constants, rate);
        BattleRules rules = Read<BattleRules>(BattleRulesDataWriter.RulesPath);

        Assert.Equal(expected.Team1Places, rules.Team1Places);
        Assert.Equal(expected.Team2Places, rules.Team2Places);
        Assert.Equal(expected, rules with { Team1Places = expected.Team1Places, Team2Places = expected.Team2Places });
        Assert.Equal(BattleRulesDataWriter.HudSettings(project.Hud.Constants, rate), Read<BattleHudSettings>(BattleRulesDataWriter.HudSettingsPath));
        BattleConfiguration battle = Read<BattleConfiguration>(BattleRulesDataWriter.DefaultBattlePath);
        Assert.Equal(BattleRulesDataWriter.DefaultBattle, BattleConfiguration.Create(battle.Team1, battle.Team2, battle.Arena, battle.Difficulty));
        Assert.Equal("Player1", (string?)project.Json(BattleRulesDataWriter.DefaultBattlePath)["data"]!["Team1"]!["Controller"]);
    }

    [Fact]
    public void The_game_finds_the_world_of_every_arena_in_the_catalogue()
    {
        AssetCatalog.Load(Path.Combine(project.Output, "AssetInfos.json"));

        for (int arena = 1; arena <= BattleConfiguration.ArenaCount; arena++)
            Assert.Equal(BattleArenas.WorldName(arena), AssetCatalog.GetByFileName(BattleArenas.WorldPath(arena))?.Name);
        Assert.Null(AssetCatalog.GetByFileName("Arenas/arena-1.world"));
    }

    [Fact]
    public void Pictures_are_packed_in_rows_without_touching()
    {
        SheetPicture Make(string name, int width, int height) => new(name, new PsxImageDecoder.RgbaImage(width, height, Enumerable.Repeat((byte)255, width * height * 4).ToArray()));

        SpriteSheet sheet = SpriteSheet.Pack([Make("a", 4, 2), Make("b", 5, 3), Make("c", 1, 1), Make("d", 12, 1)], maximumWidth: 10);

        Assert.Equal((new Rectangle(0, 0, 4, 2), new Rectangle(5, 0, 5, 3), new Rectangle(0, 4, 1, 1), new Rectangle(0, 6, 12, 1)),
            (sheet.Places["a"], sheet.Places["b"], sheet.Places["c"], sheet.Places["d"]));
        Assert.Equal((12, 7), (sheet.Image.Width, sheet.Image.Height));
        Assert.Equal(4 * 2 + 5 * 3 + 1 + 12, sheet.Image.Rgba.Chunk(4).Count(pixel => pixel[3] == 255));
    }
}
