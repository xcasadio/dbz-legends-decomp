using CasaEngine.Framework.Application;
using CasaEngine.Framework.Assets;
using CasaEngine.Framework.Audio;

namespace DbzLegendsGame.Battle;

/// <summary>Sounds of the project kept loaded for a battle, and played by their name.</summary>
public sealed class BattleSoundBank : IDisposable
{
    private readonly CasaEngineGame _game;
    private readonly object _owner;
    private readonly Dictionary<string, AssetHandle<SoundAsset>> _sounds = [];

    /// <param name="owner">The world the sounds belong to: they stop with it.</param>
    /// <exception cref="InvalidOperationException">The project has no sound with one of the names.</exception>
    public BattleSoundBank(CasaEngineGame game, object owner, IEnumerable<string> names)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(names);
        _game = game;
        _owner = owner;
        try
        {
            foreach (string name in names)
            {
                AssetInfo info = AssetCatalog.Get(name) ?? throw new InvalidOperationException($"The project has no sound '{name}'.");
                _sounds.Add(name, game.AssetContentManager.Acquire<SoundAsset>(info.Id));
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <exception cref="KeyNotFoundException">The sound is not one of the bank.</exception>
    public void Play(string name) => _game.AudioSystemComponent?.Service?.PlaySound(_sounds[name].Asset, _owner);

    public void Dispose()
    {
        foreach (AssetHandle<SoundAsset> sound in _sounds.Values)
            sound.Dispose();
        _sounds.Clear();
    }
}
