using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;

internal class PerishComparer : IComparer<ItemStack> {
    private readonly Dictionary<object, Freshness?> freshness;
    private readonly IComparer<ItemStack> fallback;

    public PerishComparer(IInventory inventory, FreshnessReader reader, IComparer<ItemStack> fallback) {
        this.fallback = fallback;
        freshness = inventory
            .Where(x => x?.Itemstack != null)
            .ToDictionary(x => (object) x.Itemstack, x => reader.Read(x), ReferenceEqualityComparer.Instance);
    }

    public int Compare(ItemStack x, ItemStack y) {
        if (x == null || y == null) return fallback.Compare(x, y);

        int res = Compare(freshness[x], freshness[y]);
        return (res != 0) ? res : fallback.Compare(x, y);
    }

    // Non-perishables last.
    private static int Compare(Freshness? x, Freshness? y) {
        if (x.HasValue && y.HasValue) return x.Value.CompareTo(y.Value);
        if (x.HasValue) return -1;
        if (y.HasValue) return 1;
        return 0;
    }
}
