using HarmonyLib;
using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;
public class Main : ModSystem {
    public const string ID = "chestorganizerperish";

    private const string OrderID = ID + ".order";

    private Harmony harmony;

    public override bool ShouldLoad(EnumAppSide side) 
        => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api) {
        harmony = new Harmony(ID);
        var config = Config.Load(api, Mod.Logger);
        var perishRate = new PerishRate(api);

        TryApply(ID, "sorting by perish time", x => SortPatch.Apply(x));
        TryApply(OrderID, "ordering of merged containers", 
            x => OrderPatch.Apply(x, new ContainerRanking(config), perishRate.Measure, 
                config.RememberManualOrder ? new ManualOrder(api, Mod.Logger) : null));
    }

    private void TryApply(string id, string feature, Action<Harmony> apply) {
        try {
            apply(new Harmony(id));
        } catch (Exception e) {
            // Chest Organizer still works without us, so don't take the game down.
            harmony.UnpatchAll(id);
            Mod.Logger.Error($"This version of Chest Organizer is not supported, {feature} is disabled.");
            Mod.Logger.Error(e);
        }
    }

    public override void Dispose() {
        harmony?.UnpatchAll(ID);
        harmony?.UnpatchAll(OrderID);
    }
}
