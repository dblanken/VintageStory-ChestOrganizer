using System.Collections.Generic;
using System.Linq;
using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;

// Measures how fast food perishes in a container, lower is better. Asking the inventory about
// actual food includes everything that affects it: container type, room and changes by other mods.
internal class PerishRate {
    private static readonly EnumFoodCategory[] Categories = {
        EnumFoodCategory.Fruit,
        EnumFoodCategory.Vegetable,
        EnumFoodCategory.Protein,
        EnumFoodCategory.Grain,
        EnumFoodCategory.Dairy,
    };

    private readonly ICoreClientAPI api;
    private List<ItemStack> samples;

    public PerishRate(ICoreClientAPI api) {
        this.api = api;
    }

    public double Measure(BlockEntity entity, InventoryBase inventory) {
        // Containers cache which room they are in, and on the client only update it here.
        entity.GetBlockInfo(api.World.Player, new StringBuilder());

        samples ??= FindSamples();
        return samples
            .Select(x => (double) inventory.GetTransitionSpeedMul(EnumTransitionType.Perish, x))
            .DefaultIfEmpty(1.0)
            .Average();
    }

    // One perishable food of each category, since containers can treat them differently.
    private List<ItemStack> FindSamples() 
        => Categories
            .Select(category => api.World.Collectibles.FirstOrDefault(x => IsPerishable(x, category)))
            .Where(x => x != null)
            .Select(x => new ItemStack(x))
            .ToList();

    private static bool IsPerishable(CollectibleObject item, EnumFoodCategory category) 
        => item?.Code != null
            && item.NutritionProps?.FoodCategory == category
            && (item.TransitionableProps?.Any(x => x.Type == EnumTransitionType.Perish) ?? false);
}
