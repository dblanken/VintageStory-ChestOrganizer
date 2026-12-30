using System.Collections.Generic;
using System.Text;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;

public class PerishComparer : IComparer<ItemStack> {
    private readonly IWorldAccessor world;
    private readonly IInventory inventory;
    private readonly IComparer<ItemStack> fallback;

    public PerishComparer(IWorldAccessor world, IInventory inventory, IComparer<ItemStack> fallback) {
        this.world = world;
        this.inventory = inventory;
        this.fallback = fallback;
    }

    public int Compare(ItemStack x, ItemStack y) {
        if (x == null || y == null) return fallback.Compare(x, y);

        int res = CompareHours(GetPerishHours(x), GetPerishHours(y));
        return (res != 0) ? res : fallback.Compare(x, y);
    }

    // Soonest to perish first, non-perishables last.
    private static int CompareHours(double? x, double? y) {
        if (x.HasValue && y.HasValue) return x.Value.CompareTo(y.Value);
        if (x.HasValue) return -1;
        if (y.HasValue) return 1;
        return 0;
    }

    private double? GetPerishHours(ItemStack stack) {
        var slot = FindSlot(stack);
        if (slot == null) return null;

        var sb = new StringBuilder();
        stack.Collectible?.GetHeldItemInfo(slot, sb, world, false);

        double? hours = PerishParser.ParseTooltip(sb.ToString());
        if (hours.HasValue)
            world.Logger.Debug($"[PerishSort] {stack.GetName()} -> {hours:F0}h ({hours/24:F1}d)");
        return hours;
    }

    private ItemSlot FindSlot(ItemStack stack) {
        for (int i = 0; i < inventory.Count; i++) {
            var slot = inventory[i];
            if (slot?.Itemstack == stack) return slot;
        }
        return null;
    }
}
