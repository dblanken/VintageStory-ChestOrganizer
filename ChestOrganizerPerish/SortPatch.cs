using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;
using static Reflect;
using SortFunc = Action<IInventory, IComparer<ItemStack>, ICoreClientAPI, bool>;

internal static class SortPatch {
    private const string OriginalTooltip = "chestorganizer:sort";
    private const string Tooltip         = Main.ID + ":sort";

    private static SortFunc sort;
    private static IComparer<ItemStack> byCode;

    public static void Apply(Harmony harmony) {
        var titleBar = FindType("TitleBarAdditions");
        var comparer = FindType("Comparer");
        var sorter   = FindType("Sorter");

        byCode = (IComparer<ItemStack>) FindField(comparer, "Code").GetValue(null);
        sort = FindMethod(sorter, "Sort", typeof(IInventory), typeof(IComparer<ItemStack>), typeof(ICoreClientAPI), typeof(bool))
            .CreateDelegate<SortFunc>();

        harmony.Patch(FindMethod(titleBar, "Sort"),
            prefix: new HarmonyMethod(typeof(SortPatch), nameof(SortPrefix)));
        harmony.Patch(FindMethod(titleBar, "Activate", typeof(ICoreClientAPI), typeof(InventoryBase), typeof(GuiDialog)),
            transpiler: new HarmonyMethod(typeof(SortPatch), nameof(TooltipTranspiler)));
    }

    private static bool SortPrefix(ICoreClientAPI ___api, InventoryBase ___inventory) {
        var keys = ___api.Input.KeyboardKeyState;
        if (!keys[(int) GlKeys.LControl] && !keys[(int) GlKeys.RControl]) return true;

        sort(___inventory, new PerishComparer(___inventory, new FreshnessReader(___api), byCode), ___api, true);
        return false;
    }

    private static IEnumerable<CodeInstruction> TooltipTranspiler(IEnumerable<CodeInstruction> instructions) {
        foreach (var instruction in instructions) {
            if (instruction.opcode == OpCodes.Ldstr && (string) instruction.operand == OriginalTooltip) {
                instruction.operand = Tooltip;
            }
            yield return instruction;
        }
    }
}
