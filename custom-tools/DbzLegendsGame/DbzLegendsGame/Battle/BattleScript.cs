using CasaEngine.Framework.Application;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Gameplay;
using CasaEngine.Framework.Input;
using CasaEngine.Framework.Scene.Entities;
using CasaEngine.Framework.Scene.Entities.Components;
using CasaEngine.Framework.Scene.World;
using DbzLegendsGame.Battle.Contracts;
using Microsoft.Xna.Framework;

namespace DbzLegendsGame.Battle;

/// <summary>
/// The script of an arena where a battle is played: it brings in the fighters the menus chose, or those of the default battle of
/// the project, then starts <see cref="BattleGameplayMode"/>.
/// </summary>
public sealed class BattleScript : ArenaScript
{
    private GameSession _session = null!;
    private BattleDocuments _documents = null!;

    public override void InitializeWithWorld(World world)
    {
        base.InitializeWithWorld(world);
        _session = BattleData.SessionOf(world.Game);
        _documents = BattleDocuments.Load(world.Game.AssetContentManager);
        foreach (BattleSide side in Enum.GetValues<BattleSide>())
        {
            IReadOnlyList<int> fighters = _session.Configuration.TeamOf(side).Fighters;
            for (int place = 0; place < fighters.Count; place++)
            {
                string name = BattleGameplayMode.FighterName((int)side * BattleSeats.TeamSize + place);
                Vector3 start = BattleGameplayMode.StartPlace(_documents.Rules, side, place);
                Spawn(world, BattleGameplayMode.FighterAsset(_documents.FighterFlights.Of(fighters[place]).Code), name, start);
                Spawn(world, BattleGameplayMode.ShadowAsset, name + BattleGameplayMode.ShadowSuffix, start with { Y = 0 });
            }
        }
    }

    public override void OnBeginPlay(World world)
    {
        base.OnBeginPlay(world);
        CasaEngineGame game = world.Game;
        CameraComponent camera = Find(world, CameraName).GetRequiredComponent<CameraComponent>();
        BattlePad[] pads = [Pad(PlayerIndex.One), Pad(PlayerIndex.Two)];
        PlayerIndex owner = BattleKeyboard.OwnerFor(_session.Configuration, game.InputComponent.GamePadManager.IsGamePadConnected);
        PlayerInputMappings actions = game.InputComponent.PlayerInputMappings;
        var keyboard = new BattleKeyboard((player, name) => actions.TryGet(player, name, out InputMapping action)
            ? action
            : throw new InvalidOperationException($"The player input mapping has no action '{name}'."), owner);
        IEnumerable<int> characters = _session.Configuration.Team1.Fighters.Concat(_session.Configuration.Team2.Fighters);
        var bank = new BattleSoundBank(game, world, BattleSounds.NamesOf(characters.Select(_documents.FighterMelees.Of)));
        world.SetGameplayMode(new BattleGameplayMode(_session, _documents, pads, new Random(), keyboard, bank));

        BattlePad Pad(PlayerIndex player)
        {
            var controller = new PlayerController { Player = new LocalPlayer { ControllerId = player } };
            return new BattlePad(new PlayerInput(controller, game.InputComponent), camera, controller);
        }
    }

    private static void Spawn(World world, string asset, string name, Vector3 place)
    {
        if (AssetCatalog.Get(asset) is null)
            throw new InvalidOperationException($"The project has no entity '{asset}'.");
        Entity entity = world.SpawnEntity<Entity>(asset);
        entity.Name = name;
        entity.RootComponent.LocalPosition = place;
    }
}
