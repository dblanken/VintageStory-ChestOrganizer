using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;

namespace ChestOrganizerPerish;

// Reads how fresh food is regardless of the container it is stored in, so that
// moving it does not change how it compares to other food.
internal class FreshnessReader {
    private const EnumTransitionType Perish = EnumTransitionType.Perish;

    private readonly ICoreClientAPI api;

    public FreshnessReader(ICoreClientAPI api) {
        this.api = api;
    }

    // Null if it does not perish.
    public Freshness? Read(ItemSlot slot) {
        // Reading the state also updates it, so leave the actual stack alone.
        var stack = slot.Itemstack.Clone();
        if (stack.Collectible is not BlockContainer container || HasTransitions(stack)) {
            return Read(stack, slot, 1f);
        }

        // Crocks, pots, bowls and buckets do not perish, but what is in them does. Unlike the effect
        // of the storage container, that of the crock follows the food around and so is included.
        var content = container.GetNonEmptyContents(api.World, stack)?.FirstOrDefault(HasTransitions);
        if (content == null) return null;
        float modifier = container.GetContainingTransitionModifierContained(api.World, new DummySlot(stack), Perish);
        return Read(content, slot, modifier);
    }

    private Freshness? Read(ItemStack food, ItemSlot storedIn, float modifier) {
        if (modifier <= 0f) return null;

        // The time since the last update was still spent in the actual container.
        var inventory = new DummyInventory(api);
        inventory.OnAcquireTransitionSpeed += (type, _, _) 
            => modifier * (storedIn.Inventory?.GetTransitionSpeedMul(type, storedIn.Itemstack) ?? 1f);
        var slot = new DummySlot(food, inventory);
        slot.MarkedDirty += () => true;

        var state = food.Collectible
            .UpdateAndGetTransitionStates(api.World, slot)
            ?.FirstOrDefault(x => x.Props.Type == Perish);
        if (state == null) return null;

        var calendar = api.World.Calendar;
        return Freshness.Create(state.TransitionLevel, state.FreshHoursLeft / modifier, calendar.HoursPerDay, calendar.DaysPerYear);
    }

    private bool HasTransitions(ItemStack stack) 
        => stack.Collectible?.GetTransitionableProperties(api.World, stack, null)?.Length > 0;
}
