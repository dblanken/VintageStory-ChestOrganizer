using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Xunit;

namespace ChestOrganizerPerish.Tests;

public class FreshnessReaderTests {
    private readonly TestGame game = new();

    private Freshness? Read(ItemStack stack, float room = 1f, bool vessel = false) 
        => new FreshnessReader(game.Api).Read(game.Inventory(room, vessel, stack)[0]);

    [Theory]
    [InlineData(1f, false)]
    [InlineData(0.3f, false)]
    [InlineData(1f, true)]
    [InlineData(0.3f, true)]
    public void StorageContainer_DoesNotMatter(float room, bool vessel) {
        Assert.Equal(240.0, Read(TestGame.Food(game.Grain, 240f), room, vessel)!.Value.HoursLeft, 3);
    }

    [Fact]
    public void Spoiling_GivesPercent() {
        Assert.Equal(70.0, Read(TestGame.Food(game.Fruit, -70f))!.Value.SpoiledPercent);
    }

    [Fact]
    public void NonPerishable_GivesNull() {
        Assert.Null(Read(new ItemStack(game.Stone)));
    }

    // 100 hours since the last update, at half speed in a vessel.
    [Theory]
    [InlineData(false, 200.0)]
    [InlineData(true, 250.0)]
    public void TimeSinceLastUpdate_CountsAtTheActualSpeed(bool vessel, double expected) {
        var stack = TestGame.Food(game.Grain, 300f, TestGame.Now - 100.0);
        Assert.InRange(Read(stack, 1f, vessel)!.Value.HoursLeft, expected - 1.3, expected + 1.3);
    }

    [Theory]
    [InlineData(false, 0.85)]
    [InlineData(true, 0.25)]
    public void Crock_IsReadFromContent_WithItsOwnEffect(bool isSealed, double modifier) {
        var crock = game.CrockWith(TestGame.Food(game.Fruit, 240f), isSealed);
        double expected = 240.0 / modifier;
        Assert.InRange(Read(crock)!.Value.HoursLeft, expected - 1.3, expected + 1.3);
    }

    [Fact]
    public void EmptyCrock_GivesNull() {
        Assert.Null(Read(game.CrockWith(null, false)));
    }

    [Fact]
    public void Reading_LeavesTheStackUnchanged() {
        var stacks = new[] {
            TestGame.Food(game.Grain, 300f, TestGame.Now - 100.0),
            game.CrockWith(TestGame.Food(game.Fruit, 240f, TestGame.Now - 100.0), true),
        };
        foreach (var stack in stacks) {
            string before = stack.Attributes.ToJsonToken();
            Read(stack);
            Assert.Equal(before, stack.Attributes.ToJsonToken());
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Comparer_SortsMostUrgentFirst_AndNonPerishablesAndEmptyLast(bool vessel) {
        var expected = new ItemStack?[] {
            TestGame.Food(game.Fruit, -70f),
            TestGame.Food(game.Fruit, -10f),
            TestGame.Food(game.Grain, 240f),
            TestGame.Food(game.Fruit, 288f),
            game.CrockWith(TestGame.Food(game.Fruit, 240f), true),
            new ItemStack(game.Stone),
            null,
        };
        var inventory = game.Inventory(1f, vessel, expected.Reverse().ToArray());
        var comparer = new PerishComparer(inventory, new FreshnessReader(game.Api), ChestOrganizer.Comparer.Code);
        var sorted = inventory.Select(x => x.Itemstack).Order(comparer).ToArray();
        Assert.Equal(expected, sorted, (IEqualityComparer<ItemStack?>) ReferenceEqualityComparer.Instance);
    }
}
