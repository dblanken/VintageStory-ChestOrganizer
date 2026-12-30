using System.Text;
using Vintagestory.API.Common;
using Xunit;

namespace ChestOrganizerPerish.Tests;

public class PerishRateTests {
    private class TestEntity : BlockEntity {
        public int Refreshed = 0;
        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc) => Refreshed++;
    }

    private readonly TestEntity entity = new();

    private double Measure(TestGame game, float room, bool vessel) 
        => new PerishRate(game.Api).Measure(entity, game.Inventory(room, vessel));

    [Theory]
    [InlineData(1f, false, 1.0)]
    [InlineData(1f, true, 0.85)]        // Vegetables 0.75, grain 0.5 and three categories at 1
    [InlineData(0.3f, false, 0.3)]
    [InlineData(0.3f, true, 0.255)]
    public void IncludesContainerAndRoom(float room, bool vessel, double expected) {
        Assert.Equal(expected, Measure(new TestGame(), room, vessel), 3);
    }

    [Fact]
    public void WithoutAnyFood_AllContainersAreEqual() {
        Assert.Equal(1.0, Measure(new TestGame(withFood: false), 0.3f, true));
    }

    [Fact]
    public void RefreshesTheRoomFirst() {
        Measure(new TestGame(), 1f, false);
        Assert.Equal(1, entity.Refreshed);
    }
}
