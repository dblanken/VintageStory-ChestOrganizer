using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;
using SortFunc = Action<IInventory, IComparer<ItemStack>, ICoreClientAPI, bool>;

// Chest Organizer is only accessed by reflection, so that this mod does not need
// to be rebuilt for each of its releases.
internal static class SortPatch {
    private const string OriginalTooltip = "chestorganizer:sort";
    private const string Tooltip         = Main.ID + ":sort";

    private static SortFunc sort;
    private static IComparer<ItemStack> byCode;

    public static void Apply(Harmony harmony) {
        var titleBar = FindType("TitleBarAdditions");
        var comparer = FindType("Comparer");
        var sorter   = FindType("Sorter");

        byCode = (IComparer<ItemStack>) Require(AccessTools.Field(comparer, "Code"), "Comparer.Code").GetValue(null);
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

        sort(___inventory, new PerishComparer(___api.World, ___inventory, byCode), ___api, true);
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

    private static Type FindType(string name) 
        => Require(AccessTools.TypeByName("ChestOrganizer." + name), name);

    private static MethodInfo FindMethod(Type type, string name, params Type[] args) 
        => Require(AccessTools.Method(type, name, args), $"{type.Name}.{name}");

    private static T Require<T>(T member, string name) where T : class 
        => member ?? throw new MissingMemberException($"Could not find {name} in Chest Organizer.");
}
