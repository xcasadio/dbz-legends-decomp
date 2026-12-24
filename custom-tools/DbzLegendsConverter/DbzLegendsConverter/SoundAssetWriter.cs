using CasaEngine.EditorServices;
using CasaEngine.Framework.Audio;
using Newtonsoft.Json.Linq;

namespace DbzLegendsConverter;

/// <summary>Writes the <c>.sound</c> assets of the menus and of the battles, with ids that stay from run to run.</summary>
public static class SoundAssetWriter
{
    /// <summary>The id of a sound of the project.</summary>
    public static Guid IdOf(string directory, string name) => Ids.For("sound:" + Path.Combine(directory, name + ".sound"));

    /// <returns>The id of the asset in the catalog.</returns>
    public static Guid Write(string directory, SoundAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        string relativePath = Path.Combine(directory, asset.Name + ".sound");
        if (!EditorAssetWriterService.TrySerializeAsset(asset, out JObject document))
            throw new InvalidOperationException("The engine does not write sound assets.");

        // A SoundAsset cannot be built with a given id: the document takes the one that stays from run to run.
        Guid id = IdOf(directory, asset.Name);
        document["id"] = id.ToString();
        EditorAssetWriterService.SaveDocument(relativePath, document);
        EditorAssetCatalogService.Add(id, asset.Name, relativePath);
        return id;
    }
}
