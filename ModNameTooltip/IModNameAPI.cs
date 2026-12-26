using System.Diagnostics.CodeAnalysis;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.TerrainFeatures;

namespace ModNameTooltip;

public interface IModNameInfo
{
    /// <summary>The mod's unique id</summary>
    string ModId { get; }

    /// <summary>The mod info, if this entry matches a real mod</summary>
    IModInfo? ModInfo { get; }

    /// <summary>The mod's name, derived from either the manifest or the special translation asset</summary>
    string ModName { get; }

    /// <summary>Display color for this mod's name</summary>
    Color ModNameColor { get; }
}

public interface IModNameAPI
{
    #region fetch
    /// <summary>
    /// Try and get info about which mod added an item using a real item instance.
    /// Supports all vanilla item types, but not mod added item definitions.
    /// </summary>
    /// <param name="item">Item to find mod name for</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName(Item? item, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a recipe using a real recipe instance.
    /// Supports crafting and cooking recipes.
    /// </summary>
    /// <param name="recipe">The crafting recipe to find mod name for</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns></returns>
    bool TryGetModName(CraftingRecipe? recipe, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a character using a real character instance. This supports:
    /// <list type="bullet">
    /// <item>NPC</item>
    /// <item>Pet</item>
    /// <item>FarmAnimal</item>
    /// </list>
    /// </summary>
    /// <param name="character">The character to find mod name for</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName(Character? character, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a terrain feature using a real terrain feature instance. This supports:
    /// <list type="bullet">
    /// <item>HoeDirt/Crop</item>
    /// <item>Tree (a.k.a. wild trees)</item>
    /// <item>FruitTree</item>
    /// </list>
    /// </summary>
    /// <param name="terrainFeature">The terrain feature to find mod id for</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName(TerrainFeature? terrainFeature, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a building using a real building instance.
    /// </summary>
    /// <param name="building">The building to get mod name for</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName(Building? building, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a location using a real location instance.
    /// Note that cellars and mines are normalized to the shared data and
    /// Farm will use Farm_<farmtype> just like how GameLocation.GetData works.
    /// </summary>
    /// <param name="location">The location to get mod name for</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName(GameLocation? location, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added an event using a real event instance.
    /// </summary>
    /// <param name="sdvEvent">The event to get mod name for</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName(Event? sdvEvent, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added an item using the item id
    /// </summary>
    /// <param name="itemId">The item id, qualified or unqualified</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromItemId(string itemId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a crafting recipe using the recipe id
    /// </summary>
    /// <param name="recipeId">The crafting recipe id</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns></returns>
    bool TryGetModName_CraftingRecipe(string recipeId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a cooking recipe using the recipe id
    /// </summary>
    /// <param name="recipe">The cooking recipe id</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns></returns>
    bool TryGetModName_CookingRecipe(string recipeId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a NPC using the name
    /// </summary>
    /// <param name="npcName">The NPC's internal name</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromNpcName(string npcName, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a pet using the pet type
    /// </summary>
    /// <param name="itemId">The item id, qualified or unqualified</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromPetType(string petType, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a farm animal using the farm animal type
    /// </summary>
    /// <param name="farmAnimalType">The farm animal type</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromFarmAnimalType(string farmAnimalType, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a crop using the crop id
    /// </summary>
    /// <param name="cropId">The crop id</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromCropId(string cropId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a wild tree using the tree id
    /// </summary>
    /// <param name="treeId">The tree id</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromWildTreeId(string treeId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a wild tree using the tree id
    /// </summary>
    /// <param name="treeId">The tree id</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromFruitTreeId(string treeId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a building using the building id
    /// </summary>
    /// <param name="buildingId">The building id</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromBuildingId(string buildingId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a location using the location internal name
    /// </summary>
    /// <param name="locationId">The location internal name</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromLocationId(string locationId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added a particular mail using the mail id
    /// </summary>
    /// <param name="mailId">The mail id</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromMailId(string mailId, [NotNullWhen(true)] out IModNameInfo? modName);

    /// <summary>
    /// Try and get info about which mod added any particular key using the asset name and asset id.
    /// This is primarily used for events, but does work for other traced assets.
    /// You can obtain the event asset name from location id by:
    /// <code>
    /// IAssetName eventAsset = Helper.GameContent.ParseAssetName($"Data/Events/{locationId}");
    /// </code>
    /// </summary>
    /// <param name="assetName">The traced asset</param>
    /// <param name="assetId">The id to check within the asset</param>
    /// <param name="modName">A <see cref="IModNameInfo"/> record containing info about the mod.</param>
    /// <returns>True if the mod is found</returns>
    bool TryGetModName_FromAssetAndId(
        IAssetName assetName,
        string assetId,
        [NotNullWhen(true)] out IModNameInfo? modName
    );
    #endregion

    #region register
    /// <summary>
    /// Try and register an asset associated with an item type identifer such as '(TR)'.
    /// This allows mod name tooltips to support your custom item type.
    /// Once the asset has been loaded you can fetch what mod added a particular entry with <see cref="TryGetModName(Item? item, out IModNameInfo? modName)"/>.
    /// </summary>
    /// <remarks>
    /// If the asset has already been loaded prior to the trace registration, you'll have to invalidate
    /// then load the asset before their mod name info will be populated.
    /// </remarks>
    /// <param name="itemTypeId">The item type identifier</param>
    /// <param name="assetName">The asset name to trace</param>
    /// <returns></returns>
    void RegisterItemDefinitionTrace(string itemTypeId, IAssetName assetName);
    #endregion
}
