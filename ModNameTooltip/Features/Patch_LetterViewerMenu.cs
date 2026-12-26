using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ModNameTooltip.Features;

public static class Patch_LetterViewerMenu
{
    private static readonly MethodInfo letterViewerMenuDraw = AccessTools.DeclaredMethod(
        typeof(LetterViewerMenu),
        nameof(LetterViewerMenu.draw)
    );
    private static HarmonyMethod LetterViewerMenuDrawTranspiler =>
        new(typeof(Patch_LetterViewerMenu), nameof(LetterViewerMenu_draw_Transpiler));

    private static readonly MethodInfo collectionsPageHover = AccessTools.DeclaredMethod(
        typeof(CollectionsPage),
        nameof(CollectionsPage.performHoverAction)
    );
    private static HarmonyMethod CollectionsPageHoverTranspiler =>
        new(typeof(Patch_LetterViewerMenu), nameof(CollectionsPage_performHoverAction_Transpiler));

    public static void Toggle()
    {
        if (ModEntry.config.Enable_Mail)
        {
            try
            {
                ModEntry.harmony.Patch(original: letterViewerMenuDraw, transpiler: LetterViewerMenuDrawTranspiler);
            }
            catch (Exception ex)
            {
                ModEntry.Log($"Failed to Patch_LetterViewerMenu (draw) \n{ex}", LogLevel.Error);
            }
            try
            {
                ModEntry.harmony.Patch(original: collectionsPageHover, transpiler: CollectionsPageHoverTranspiler);
            }
            catch (Exception ex)
            {
                ModEntry.Log($"Failed to Patch_LetterViewerMenu (hover) \n{ex}", LogLevel.Error);
            }
        }
        else
        {
            ModEntry.harmony.Unpatch(
                original: letterViewerMenuDraw,
                HarmonyPatchType.Transpiler,
                harmonyID: ModEntry.ModId
            );
            ModEntry.harmony.Unpatch(
                original: collectionsPageHover,
                HarmonyPatchType.Transpiler,
                harmonyID: ModEntry.ModId
            );
        }
    }

    private static IEnumerable<CodeInstruction> LetterViewerMenu_draw_Transpiler(
        IEnumerable<CodeInstruction> instructions,
        ILGenerator generator
    )
    {
        try
        {
            CodeMatcher matcher = new(instructions, generator);

            matcher
                .MatchStartForward([
                    new(OpCodes.Call, AccessTools.PropertyGetter(typeof(Game1), nameof(Game1.options))),
                    new(OpCodes.Callvirt, AccessTools.PropertyGetter(typeof(Options), nameof(Options.SnappyMenus))),
                    new(OpCodes.Brfalse_S),
                ])
                .ThrowIfNotMatch("Failed to find '!Game1.options.SnappyMenus'");

            CodeInstruction jmpTarget = matcher.Instruction.Clone();
            matcher.Opcode = OpCodes.Ldarg_0;
            matcher.Operand = null;

            matcher
                .Advance(1)
                .Insert([
                    new(OpCodes.Ldarg_1),
                    new(OpCodes.Call, AccessTools.DeclaredMethod(typeof(Patch_LetterViewerMenu), nameof(DrawModName))),
                    jmpTarget,
                ]);

            return matcher.Instructions();
        }
        catch (Exception ex)
        {
            ModEntry.Log($"Failed in LetterViewerMenu_draw_Transpiler\n{ex}", LogLevel.Error);
            return instructions;
        }
    }

    private static IEnumerable<CodeInstruction> CollectionsPage_performHoverAction_Transpiler(
        IEnumerable<CodeInstruction> instructions,
        ILGenerator generator
    )
    {
        try
        {
            CodeMatcher matcher = new(instructions, generator);
            // IL_012a: ldloc.s 4
            // IL_012c: ldfld string StardewValley.Menus.ClickableComponent::name
            // IL_0131: ldloc.s 4
            // IL_0133: ldfld string StardewValley.Menus.ClickableComponent::name
            matcher
                .MatchStartForward([
                    new(inst => inst.IsLdloc()),
                    new(
                        OpCodes.Ldfld,
                        AccessTools.DeclaredField(typeof(ClickableComponent), nameof(ClickableComponent.name))
                    ),
                    new(inst => inst.IsLdloc()),
                    new(
                        OpCodes.Ldfld,
                        AccessTools.DeclaredField(typeof(ClickableComponent), nameof(ClickableComponent.name))
                    ),
                ])
                .ThrowIfNotMatch("Failed to match 'item.name.<...>(item.name.'");

            CodeInstruction ldloc = matcher.Instruction.Clone();

            // IL_0156: ldsfld class [MonoGame.Framework]Microsoft.Xna.Framework.Graphics.SpriteFont StardewValley.Game1::smallFont
            // IL_015b: ldc.i4 256
            // IL_0160: call string StardewValley.Game1::parseText(string, class [MonoGame.Framework]Microsoft.Xna.Framework.Graphics.SpriteFont, int32)
            // IL_0165: stfld string StardewValley.Menus.CollectionsPage::hoverText
            matcher
                .MatchEndForward([
                    new(OpCodes.Ldsfld, AccessTools.DeclaredField(typeof(Game1), nameof(Game1.smallFont))),
                    new(OpCodes.Ldc_I4, 256),
                    new(
                        OpCodes.Call,
                        AccessTools.DeclaredMethod(
                            typeof(Game1),
                            nameof(Game1.parseText),
                            [typeof(string), typeof(SpriteFont), typeof(int)]
                        )
                    ),
                    new(OpCodes.Stfld, AccessTools.DeclaredField(typeof(CollectionsPage), "hoverText")),
                ])
                .ThrowIfNotMatch("Failed to match 'hoverText = Game1.parseText('")
                .Insert([
                    ldloc,
                    new(
                        OpCodes.Call,
                        AccessTools.DeclaredMethod(typeof(Patch_LetterViewerMenu), nameof(HoverTextAddModName))
                    ),
                ]);

            for (int i = -10; i < 10; ++i)
            {
                Console.WriteLine(matcher.InstructionAt(i));
            }

            return matcher.Instructions();
        }
        catch (Exception ex)
        {
            ModEntry.Log($"Failed in CollectionsPage_performHoverAction_Transpiler\n{ex}", LogLevel.Error);
            return instructions;
        }
    }

    private static string HoverTextAddModName(string hoverText, ClickableTextureComponent item)
    {
        string mailId = ArgUtility.SplitBySpaceAndGet(item.name, 0);
        if (
            !string.IsNullOrEmpty(mailId)
            && ModEntry.modNameAPI.TryGetModName_FromMailId(mailId, out IModNameInfo? modNameInfo)
        )
        {
            return string.Concat(hoverText, "\n----\n", modNameInfo.ModName);
        }
        return hoverText;
    }

    private static void DrawModName(LetterViewerMenu letterViewerMenu, SpriteBatch sb)
    {
        if (
            letterViewerMenu.scale == 1f
            && !string.IsNullOrEmpty(letterViewerMenu.mailTitle)
            && ModEntry.modNameAPI.TryGetModName_FromMailId(letterViewerMenu.mailTitle, out IModNameInfo? modNameInfo)
        )
        {
            Color textColor;
            Color shadowColor;
            if (letterViewerMenu.getTextColor() is Color lvmColor)
            {
                textColor = lvmColor;
                shadowColor = lvmColor * 0.3f;
            }
            else
            {
                textColor = modNameInfo.ModNameColor;
                shadowColor = Game1.textShadowDarkerColor * 0.3f;
            }
            Vector2 textSize = Game1.dialogueFont.MeasureString(modNameInfo.ModName);
            Utility.drawTextWithColoredShadow(
                sb,
                modNameInfo.ModName,
                Game1.dialogueFont,
                new Vector2(
                    letterViewerMenu.xPositionOnScreen + 24,
                    letterViewerMenu.yPositionOnScreen + letterViewerMenu.height - textSize.Y - 16
                ),
                textColor,
                shadowColor,
                numShadows: 2
            );
        }
    }
}
