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
    private static readonly HarmonyMethod letterViewerMenuDrawTranspiler = new(
        typeof(Patch_LetterViewerMenu),
        nameof(LetterViewerMenu_draw_Transpiler)
    );

    public static void Toggle()
    {
        if (ModEntry.config.Enable_Mail)
        {
            try
            {
                ModEntry.harmony.Patch(original: letterViewerMenuDraw, transpiler: letterViewerMenuDrawTranspiler);
            }
            catch (Exception ex)
            {
                ModEntry.Log($"Failed to Patch_LetterViewerMenu.Toggle \n{ex}", LogLevel.Error);
            }
        }
        else
        {
            ModEntry.harmony.Unpatch(
                original: letterViewerMenuDraw,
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
