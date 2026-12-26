global using SObject = StardewValley.Object;
using System.Diagnostics;
using HarmonyLib;
using ModNameTooltip.Features;
using ModNameTooltip.Integration;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.GameData;
using StardewValley.GameData.BigCraftables;
using StardewValley.GameData.Buildings;
using StardewValley.GameData.Characters;
using StardewValley.GameData.Crops;
using StardewValley.GameData.FarmAnimals;
using StardewValley.GameData.FruitTrees;
using StardewValley.GameData.Locations;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Pants;
using StardewValley.GameData.Pets;
using StardewValley.GameData.Shirts;
using StardewValley.GameData.Tools;
using StardewValley.GameData.Weapons;
using StardewValley.GameData.WildTrees;

namespace ModNameTooltip;

public sealed class ModEntry : Mod
{
#if DEBUG
    private const LogLevel DEFAULT_LOG_LEVEL = LogLevel.Debug;
#else
    private const LogLevel DEFAULT_LOG_LEVEL = LogLevel.Trace;
#endif

    public const string ModId = "mushymato.ModNameTooltip";
    private static IMonitor mon = null!;
    internal static IModHelper help = null!;
    internal static ModConfig config = null!;

    public const string Asset_ModNames = $"{ModId}/ModNames";

    internal static readonly Harmony harmony = new(ModId);

    internal static readonly Dictionary<IAssetName, ITraceContext> traceCtx = [];
    internal static readonly Dictionary<string, ITraceContext> itemTypeToTraceCtx = [];
    internal static ITraceContext craftingRecipeCtx = null!;
    internal static ITraceContext cookingRecipeCtx = null!;
    internal static ITraceContext npcTraceCtx = null!;
    internal static ITraceContext farmAnimalTraceCtx = null!;
    internal static ITraceContext petTraceCtx = null!;
    internal static ITraceContext cropTraceCtx = null!;
    internal static ITraceContext wildTreeTraceCtx = null!;
    internal static ITraceContext fruitTreeTraceCtx = null!;
    internal static ITraceContext buildingsTraceCtx = null!;
    internal static ITraceContext locationsTraceCtx = null!;
    internal static ITraceContext mailTraceCtx = null!;

    internal static readonly ModNameAPI modNameAPI = new();
    internal static readonly PerScreen<Draw_CursorHUD> drawCursorHUD = new(() => new(Context.ScreenId));

    public override void Entry(IModHelper helper)
    {
        I18n.Init(helper.Translation);
        mon = Monitor;
        help = helper;
        config = helper.ReadConfig<ModConfig>();

        if (!TryPatchEdit())
        {
            return;
        }

        help.Events.Content.AssetReady += OnAssetReady;
        help.Events.Content.AssetRequested += OnAssetRequested;
        help.Events.GameLoop.GameLaunched += OnGameLaunched;
        help.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        help.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        help.Events.Player.Warped += OnWarped;
        help.Events.Input.CursorMoved += OnCursorMoved;
        help.Events.Input.ButtonsChanged += OnButtonsChanged;
        help.Events.Display.RenderedHud += OnRenderedHud;

        AddItemTraceCtx<ObjectData>("(O)", "Data/Objects");
        AddItemTraceCtx<BigCraftableData>("(BC)", "Data/BigCraftables");
        AddItemTraceCtx<string>("(F)", "Data/Furniture");
        AddItemTraceCtx<WeaponData>("(W)", "Data/Weapons");
        AddItemTraceCtx<string>("(B)", "Data/Boots");
        AddItemTraceCtx<string>("(H)", "Data/hats");
        AddItemTraceCtx<MannequinData>("(M)", "Data/Mannequins");
        AddItemTraceCtx<PantsData>("(P)", "Data/Pants");
        AddItemTraceCtx<ShirtData>("(S)", "Data/Shirts");
        AddItemTraceCtx<ToolData>("(T)", "Data/Tools");
        AddItemTraceCtx<TrinketData>("(TR)", "Data/Trinkets");
        // special handling for walls and floors
        AddTraceCtxForWallsAndFloors();

        craftingRecipeCtx = AddTraceCtx<string>("Data/CraftingRecipes");
        cookingRecipeCtx = AddTraceCtx<string>("Data/CookingRecipes");
        npcTraceCtx = AddTraceCtx<CharacterData>("Data/Characters");
        farmAnimalTraceCtx = AddTraceCtx<FarmAnimalData>("Data/FarmAnimals");
        petTraceCtx = AddTraceCtx<PetData>("Data/Pets");
        cropTraceCtx = AddTraceCtx<CropData>("Data/Crops");
        wildTreeTraceCtx = AddTraceCtx<WildTreeData>("Data/WildTrees");
        fruitTreeTraceCtx = AddTraceCtx<FruitTreeData>("Data/FruitTrees");
        buildingsTraceCtx = AddTraceCtx<BuildingData>("Data/Buildings");
        locationsTraceCtx = AddTraceCtx<LocationData>("Data/Locations");
        mailTraceCtx = AddTraceCtx<string>("Data/mail");

        help.ConsoleCommands.Add("mnt-print", "Print currently traced mod names", ConsoleDebugPrint);
        help.ConsoleCommands.Add("mnt-perf", "Test performance on tracing of events", ConsoleTestPerf);

        Patch_HoverText.Toggle();
        Patch_LetterViewerMenu.Toggle();
        Patch_BetterCrafting.Apply();
    }

    private static bool TryPatchEdit()
    {
        try
        {
            harmony.Patch(
                original: AccessTools.DeclaredMethod(
                    typeof(AssetRequestedEventArgs),
                    nameof(AssetRequestedEventArgs.Edit)
                ),
                prefix: new HarmonyMethod(typeof(ModEntry), nameof(AssetRequestedEventArgs_Edit_Prefix))
                {
                    priority = Priority.First,
                }
            );
        }
        catch (Exception ex)
        {
            Log($"Failed to patch AssetRequestedEventArgs.Edit\n{ex}", LogLevel.Error);
            return false;
        }

        return true;
    }

    private void ConsoleDebugPrint(string arg1, string[] arg2)
    {
        foreach (ITraceContext ctx in traceCtx.Values)
        {
            Log(ctx.TracedAsset.Name, LogLevel.Info);
            foreach ((string key, ModNameInfo modNameText) in ctx.KeyToMod)
            {
                Log($"- {key} : {modNameText.ModName} ({modNameText.ModId})", LogLevel.Info);
            }
        }
    }

    private void ConsoleTestPerf(string arg1, string[] arg2)
    {
        const int trials = 200;
        IAssetName assetName = Helper.GameContent.ParseAssetName("Data/Objects");
        ITraceContext ctx = traceCtx[assetName];
        // warmup
        {
            help.GameContent.InvalidateCache(assetName);
            var _ = help.GameContent.Load<Dictionary<string, ObjectData>>(assetName);
        }
        // baseline
        Stopwatch stopwatch = Stopwatch.StartNew();
        ctx.Active = false;
        ConsoleTestPerf_BaseLine(trials, assetName);
        stopwatch.Stop();
        Log($"{assetName} A: {stopwatch.Elapsed.TotalMilliseconds}", LogLevel.Debug);
        double baselineValue = stopwatch.Elapsed.TotalMilliseconds;

        stopwatch.Restart();
        ctx.Active = true;
        ConsoleTestPerf_Tracing(trials, assetName);
        stopwatch.Stop();
        Log($"{assetName} B: {stopwatch.Elapsed.TotalMilliseconds}", LogLevel.Debug);
        Log($"{assetName} Compare {stopwatch.Elapsed.TotalMilliseconds / baselineValue:P2}", LogLevel.Info);
    }

    private static void ConsoleTestPerf_BaseLine(int trials, IAssetName assetName)
    {
        for (int i = 0; i < trials; i++)
        {
            help.GameContent.InvalidateCache(assetName);
            var _ = help.GameContent.Load<Dictionary<string, ObjectData>>(assetName);
        }
    }

    private static void ConsoleTestPerf_Tracing(int trials, IAssetName assetName)
    {
        for (int i = 0; i < trials; i++)
        {
            help.GameContent.InvalidateCache(assetName);
            var _ = help.GameContent.Load<Dictionary<string, ObjectData>>(assetName);
        }
    }

    private static void ConsoleTestPerfEvents(string arg1, string[] arg2)
    {
        const int trials = 10;
        int count = 0;
        double compares = 0;
        foreach ((IAssetName assetName, ITraceContext ctx) in traceCtx)
        {
            if (!ctx.IsEvent)
                continue;
            if (!help.GameContent.DoesAssetExist<Dictionary<string, string>>(assetName))
                continue;
            // warmup
            {
                help.GameContent.InvalidateCache(assetName);
                var _ = help.GameContent.Load<Dictionary<string, string>>(assetName);
            }
            // baseline
            ctx.Active = false;
            Stopwatch stopwatch = Stopwatch.StartNew();
            for (int i = 0; i < trials; i++)
            {
                help.GameContent.InvalidateCache(assetName);
                var _ = help.GameContent.Load<Dictionary<string, string>>(assetName);
            }
            stopwatch.Stop();
            Log($"{assetName} A: {stopwatch.Elapsed.TotalMilliseconds}", LogLevel.Debug);
            double baselineValue = stopwatch.Elapsed.TotalMilliseconds;

            ctx.Active = true;
            stopwatch.Restart();
            for (int i = 0; i < trials; i++)
            {
                help.GameContent.InvalidateCache(assetName);
                var _ = help.GameContent.Load<Dictionary<string, string>>(assetName);
            }
            stopwatch.Stop();
            Log($"{assetName} B: {stopwatch.Elapsed.TotalMilliseconds}", LogLevel.Debug);
            Log($"{assetName} Compare {stopwatch.Elapsed.TotalMilliseconds / baselineValue:P2}", LogLevel.Info);
            compares += stopwatch.Elapsed.TotalMilliseconds / baselineValue;
            count++;
        }
        Log($"Aggregate {compares / count:P2}", LogLevel.Info);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        drawCursorHUD.Value.OnNewLocation(Game1.currentLocation);
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        drawCursorHUD.Value.OnNewLocation(e.NewLocation);
    }

    private void OnCursorMoved(object? sender, CursorMovedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.activeClickableMenu is not null || !config.Enable_HUD)
            return;
        drawCursorHUD.Value.CheckTileOrCursor(e.NewPosition.AbsolutePixels, e.NewPosition.Tile);
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (config.Toggle_HUD.JustPressed())
        {
            config.SetEnable_HUD(!config.Enable_HUD);
        }
        if (config.HoldToShow_HUD.IsBound)
        {
            config.SetHoldingToShow(config.HoldToShow_HUD.IsDown());
        }
        if (config.Toggle_Tooltip.JustPressed())
        {
            config.SetEnable_Tooltip(!config.Enable_Tooltip);
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        ModNameInfo.MaybeUpdateMenuColor();
        if (!Context.IsWorldReady || !config.Enable_HUD)
            return;
        drawCursorHUD.Value.OnUpdateTicked(e);
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Context.IsWorldReady || !config.Enable_HUD || Game1.activeClickableMenu is not null)
            return;
        drawCursorHUD.Value.OnRenderedHud(e);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        config.Register(
            ModManifest,
            Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu")
        );
    }

    public override object? GetApi()
    {
        return modNameAPI;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsDirectlyUnderPath("Data/Events"))
        {
            AddLocationEventTraceCtx(e.NameWithoutLocale);
        }
        if (e.NameWithoutLocale.IsEquivalentTo(Asset_ModNames))
        {
            string stringsAsset = Path.Combine("i18n", e.Name.LanguageCode.ToString() ?? "default", "mod-names.json");
            if (File.Exists(Path.Combine(help.DirectoryPath, stringsAsset)))
                e.LoadFromModFile<Dictionary<string, string>>(stringsAsset, AssetLoadPriority.Exclusive);
            else
                e.LoadFromModFile<Dictionary<string, string>>(
                    "i18n/default/mod-names.json",
                    AssetLoadPriority.Exclusive
                );
            return;
        }
        foreach (ITraceContext ctx in traceCtx.Values)
        {
            // do a bogus edit so that our prefix always happens bolb
            if (ctx.Active && ctx.TracedAsset.IsEquivalentTo(e.NameWithoutLocale))
                e.Edit(BogusEdit, AssetEditPriority.Early);
        }
    }

    private static void BogusEdit(IAssetData data) { }

    private void OnAssetReady(object? sender, AssetReadyEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo("LooseSprites/Cursors"))
        {
            ModNameInfo.ResetMenuColor();
            return;
        }
        if (traceCtx.TryGetValue(e.NameWithoutLocale, out ITraceContext? ctx))
        {
            ctx.AssetDoneEdit(e.NameWithoutLocale);
        }
    }

    internal static void AddItemTraceCtx<TValue>(string itemTypeId, string assetNameStr, bool isList = false)
    {
        itemTypeToTraceCtx[itemTypeId] = AddTraceCtx<TValue>(help.GameContent.ParseAssetName(assetNameStr), isList);
    }

    private static void AddTraceCtxForWallsAndFloors()
    {
        IAssetName assetName = help.GameContent.ParseAssetName("Data/AdditionalWallpaperFlooring");
        TraceContext<ModWallpaperOrFlooring> ctx = new(
            assetName,
            true,
            static (ctx, itemId) =>
            {
                if (int.TryParse(itemId, out _))
                {
                    return ModNameInfo.STARDEW;
                }
                string[] parts = itemId.Split(':');
                if (parts.Length > 1 && int.TryParse(parts.Last(), out int idx))
                {
                    itemId = string.Join(':', parts.Take(parts.Length - 1));
                }
                if (ctx.KeyToMod.TryGetValue(itemId, out ModNameInfo? text))
                {
                    return text;
                }
                return null;
            }
        );
        itemTypeToTraceCtx["(WP)"] = ctx;
        itemTypeToTraceCtx["(FL)"] = ctx;
        traceCtx[assetName] = ctx;
    }

    private static ITraceContext AddTraceCtx<TValue>(string assetName, bool isList = false)
    {
        return AddTraceCtx<TValue>(help.GameContent.ParseAssetName(assetName), isList);
    }

    internal static ITraceContext AddTraceCtx<TValue>(IAssetName assetName, bool isList = false)
    {
        TraceContext<TValue> ctx = new(assetName, isList);
        traceCtx[ctx.TracedAsset] = ctx;
        return ctx;
    }

    private static void AddLocationEventTraceCtx(IAssetName assetName)
    {
        if (traceCtx.ContainsKey(assetName))
            return;
        TraceContext<string> ctx = new(
            assetName,
            false,
            static (ctx, eventId) =>
            {
                foreach ((string key, ModNameInfo? modName) in ctx.KeyToMod)
                {
                    if (Event.SplitPreconditions(key)[0] == eventId)
                        return modName;
                }
                return ModNameInfo.STARDEW;
            },
            isEvent: true
        );
        traceCtx[assetName] = ctx;
        help.GameContent.InvalidateCache(assetName);
    }

    private static void AssetRequestedEventArgs_Edit_Prefix(
        AssetRequestedEventArgs __instance,
        ref Action<IAssetData> apply,
        string? onBehalfOf
    )
    {
        foreach (ITraceContext ctx in traceCtx.Values)
        {
            ctx.HandleEdit(__instance.AssetInfo, __instance.Mod, __instance.LoadOperations, ref apply, onBehalfOf);
        }
    }

    /// <summary>SMAPI static monitor Log wrapper</summary>
    /// <param name="msg"></param>
    /// <param name="level"></param>
    internal static void Log(string msg, LogLevel level = DEFAULT_LOG_LEVEL)
    {
        mon.Log(msg, level);
    }

    /// <summary>SMAPI static monitor LogOnce wrapper</summary>
    /// <param name="msg"></param>
    /// <param name="level"></param>
    internal static void LogOnce(string msg, LogLevel level = DEFAULT_LOG_LEVEL)
    {
        mon.LogOnce(msg, level);
    }

    /// <summary>SMAPI static monitor Log wrapper, debug only</summary>
    /// <param name="msg"></param>
    /// <param name="level"></param>
    [Conditional("DEBUG")]
    internal static void LogDebug(string msg, LogLevel level = DEFAULT_LOG_LEVEL)
    {
        mon.Log(msg, level);
    }
}
