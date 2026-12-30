using HarmonyLib;
using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;
public class Main : ModSystem {
    public const string ID = "chestorganizerperish";

    private Harmony harmony;

    public override bool ShouldLoad(EnumAppSide side) 
        => side == EnumAppSide.Client;

    public override void StartClientSide(ICoreClientAPI api) {
        harmony = new Harmony(ID);
        try {
            SortPatch.Apply(harmony);
        } catch (Exception e) {
            // Chest Organizer still works without us, so don't take the game down.
            harmony.UnpatchAll(ID);
            Mod.Logger.Error("This version of Chest Organizer is not supported, sorting by perish time is disabled.");
            Mod.Logger.Error(e);
        }
    }

    public override void Dispose() 
        => harmony?.UnpatchAll(ID);
}
