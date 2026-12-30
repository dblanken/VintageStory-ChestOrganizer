using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using ChestOrganizer;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Xunit;

namespace ChestOrganizerPerish.Tests;

// Runs the patches on the actual Chest Organizer. Everything that patches
// is in this class, since tests in the same class do not run in parallel.
public sealed class PatchTests : IDisposable {
    private const string HarmonyID = "chestorganizerperish.tests";

    private static readonly Type Merged = typeof(MergedInventory);
    private static readonly Type Part = Merged.GetNestedType("IncludedInventory", BindingFlags.NonPublic)!;

    private class TestEntity : BlockEntity {}

    private readonly Harmony harmony = new(HarmonyID);
    private readonly TestGame game = new();

    public void Dispose() 
        => harmony.UnpatchAll(HarmonyID);

    // As when the game is started: anything remembered has to come from the files.
    private void Start(bool rememberManualOrder = true) {
        harmony.UnpatchAll(HarmonyID);
        OrderPatch.Apply(harmony, new ContainerRanking(new Config()), new PerishRate(game.Api).Measure,
            rememberManualOrder ? new ManualOrder(game.Api, game.Logger) : null);
        // There is no GUI to show the result in.
        harmony.Patch(AccessTools.Method(Merged, "UpdateDialog"), prefix: new HarmonyMethod(typeof(PatchTests), nameof(Skip)));
    }

    private static bool Skip() => false;

    private static object? Get(object obj, string field) 
        => AccessTools.Field(obj.GetType(), field).GetValue(obj);

    private static void Set(object obj, string field, object value) 
        => AccessTools.Field(obj.GetType(), field).SetValue(obj, value);

    private object Container(string code, int x, float room = 1f, bool vessel = false) {
        var part = RuntimeHelpers.GetUninitializedObject(Part);
        var inventory = game.Inventory(room, vessel, new ItemStack?[x + 1]);
        Set(part, "Inventory", inventory);
        Set(part, "Count", inventory.Count);
        Set(part, "Entity", new TestEntity { Block = new Block { Code = new AssetLocation(code) }, Pos = new BlockPos(x, 5, 5, 0) });
        return part;
    }

    private static MergedInventory Open(params object[] containers) {
        var merged = (MergedInventory) RuntimeHelpers.GetUninitializedObject(Merged);
        Set(merged, "parts", Activator.CreateInstance(typeof(List<>).MakeGenericType(Part))!);
        foreach (var container in containers) Add(merged, container);
        return merged;
    }

    private static void Add(MergedInventory merged, object container) 
        => AccessTools.Method(Merged, "AddPart").Invoke(merged, new[] { container, false });

    private object[] Containers() => new[] {
        Container("stationarybasket-east", 0),
        Container("chest-east", 1),
        Container("storagevessel-red-fired", 2, vessel: true),
        Container("trunk-east", 3),
        Container("chest-west", 4, room: 0.3f),
    };

    private static readonly string[] Automatic = { "chest-west", "storagevessel-red-fired", "trunk-east", "chest-east", "stationarybasket-east" };
    private static readonly string[] Dragged   = { "stationarybasket-east", "chest-west", "storagevessel-red-fired", "trunk-east", "chest-east" };

    private static string[] Order(MergedInventory merged) 
        => merged.ChestEntities.Select(x => x.Block.Code.Path).ToArray();

    // Slots are looked up by these, so they must follow the order.
    private static void AssertSlotsMatch(MergedInventory merged) {
        int start = 0;
        foreach (var part in (IEnumerable) Get(merged, "parts")!) {
            Assert.Equal(start, Get(part, "Start"));
            var inventory = (InventoryBase) Get(part, "Inventory")!;
            Assert.Same(inventory[0], merged[start]);
            start += inventory.Count;
        }
        Assert.Equal(start, merged.Count);
    }

    [Fact]
    public void Opening_OrdersByPreservation() {
        Start();
        var merged = Open(Containers());
        Assert.Equal(Automatic, Order(merged));
        AssertSlotsMatch(merged);
    }

    [Fact]
    public void AddingTheSameContainerAgain_ChangesNothing() {
        Start();
        var containers = Containers();
        var merged = Open(containers);
        Add(merged, containers[4]);
        Assert.Equal(Automatic, Order(merged));
        AssertSlotsMatch(merged);
    }

    [Fact]
    public void DraggedOrder_IsKeptWhenOpenedAgain() {
        Start();
        Open(Containers()).Reorder(4, 0);
        var merged = Open(Containers());
        Assert.Equal(Dragged, Order(merged));
        AssertSlotsMatch(merged);
    }

    [Fact]
    public void DraggedOrder_SurvivesRestart() {
        Start();
        Open(Containers()).Reorder(4, 0);
        Start();
        Assert.Equal(Dragged, Order(Open(Containers())));
    }

    [Fact]
    public void DraggedOrder_IsSeparateForEachWorld() {
        Start();
        Open(Containers()).Reorder(4, 0);
        game.World = "other";
        Start();
        Assert.Equal(Automatic, Order(Open(Containers())));
    }

    [Theory]
    [InlineData("../../../evil", "order-evil.json")]
    [InlineData("..\\..\\evil", "order-evil.json")]
    [InlineData("/etc/evil", "order-etcevil.json")]
    [InlineData("03a4b9fa-4ad0-4324-84d8-a389eb26462c", "order-03a4b9fa-4ad0-4324-84d8-a389eb26462c.json")]
    public void WorldIdentifier_CannotLeaveTheFolder(string world, string expected) {
        game.World = world;
        Start();
        Open(Containers()).Reorder(4, 0);
        Assert.Equal(new[] { "chestorganizerperish/" + expected }, game.Files.Keys);
    }

    [Fact]
    public void DraggedOrder_IsForgottenWhenTurnedOff() {
        Start(rememberManualOrder: false);
        Open(Containers()).Reorder(4, 0);
        Assert.Equal(Automatic, Order(Open(Containers())));
        Assert.Empty(game.Files);
    }

    [Fact]
    public void DamagedOrderFile_IsReported_AndGivesAutomaticOrder() {
        game.Files["chestorganizerperish/order-world.json"] = "[\"1,5";
        Start();
        Assert.Equal(Automatic, Order(Open(Containers())));
        Assert.True(game.Errors > 0);
    }

    [Fact]
    public void SortPatch_FitsChestOrganizer() {
        SortPatch.Apply(harmony);
        Assert.Equal(new[] { "Activate", "Sort" }, harmony.GetPatchedMethods().Select(x => x.Name).Order());
    }
}
