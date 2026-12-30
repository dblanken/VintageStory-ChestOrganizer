using HarmonyLib;
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;
using static Reflect;
using MeasureFunc = System.Func<BlockEntity, InventoryBase, double>;

// Every container enters the merged view through AddPart, which puts it last,
// and dragging one to another place ends in Reorder.
internal static class OrderPatch {
    private static ContainerRanking ranking;
    private static MeasureFunc measure;
    private static ManualOrder manualOrder;
    private static FieldInfo partInventory;
    private static FieldInfo partEntity;
    private static MethodInfo updateCount;
    private static ConditionalWeakTable<object, object> ranks;

    // Without a manual order, only the automatic one is used.
    public static void Apply(Harmony harmony, ContainerRanking ranking, MeasureFunc measure, ManualOrder manualOrder) {
        var merged = FindType("MergedInventory");
        var part   = FindType("MergedInventory+IncludedInventory");

        OrderPatch.ranking = ranking;
        OrderPatch.measure = measure;
        OrderPatch.manualOrder = manualOrder;
        partInventory = FindField(part, "Inventory");
        partEntity    = FindField(part, "Entity");
        updateCount   = FindMethod(merged, "UpdateCount");
        ranks         = new();
        FindField(merged, "parts");

        harmony.Patch(FindMethod(merged, "AddPart", part, typeof(bool)),
            postfix: new HarmonyMethod(typeof(OrderPatch), nameof(AddPartPostfix)));
        if (manualOrder != null) {
            harmony.Patch(FindMethod(merged, "Reorder", typeof(int), typeof(int)),
                postfix: new HarmonyMethod(typeof(OrderPatch), nameof(ReorderPostfix)));
        }
    }

    private static void AddPartPostfix(InventoryBase __instance, object part, IList ___parts) {
        int last = ___parts.Count - 1;
        // It is not added if its inventory is already present.
        if (last < 0 || !ReferenceEquals(___parts[last], part)) return;

        var saved = manualOrder?.Saved ?? Array.Empty<string>();
        var arranged = ManualOrder.Arrange(saved, ___parts.Cast<object>(), GetKey, 
            (others, added) => ranking.InsertionIndex(others.Select(GetRank), GetRank(added)));
        for (int i = 0; i < arranged.Count; i++) {
            ___parts[i] = arranged[i];
        }
        updateCount.Invoke(__instance, null);
    }

    private static void ReorderPostfix(IList ___parts) 
        => manualOrder.Save(___parts.Cast<object>().Select(GetKey).ToArray());

    private static string GetKey(object part) 
        => ManualOrder.Key(((BlockEntity) partEntity.GetValue(part)).Pos);

    private static ContainerRank GetRank(object part) 
        => (ContainerRank) ranks.GetValue(part, x => MeasureRank(x));

    private static object MeasureRank(object part) {
        var entity = (BlockEntity) partEntity.GetValue(part);
        var inventory = (InventoryBase) partInventory.GetValue(part);
        return ranking.Rank(entity.Block.Code, measure(entity, inventory));
    }
}
