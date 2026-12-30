using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Xunit;

namespace ChestOrganizerPerish.Tests;

public class ContainerRankingTests {
    private static string[] Order(Config config, params (string Code, double Rate)[] added) {
        var ranking = new ContainerRanking(config);
        var codes = new List<string>();
        var ranks = new List<ContainerRank>();
        foreach (var (code, rate) in added) {
            var rank = ranking.Rank(new AssetLocation(code), rate);
            int index = ranking.InsertionIndex(ranks, rank);
            ranks.Insert(index, rank);
            codes.Insert(index, code);
        }
        return codes.ToArray();
    }

    [Fact]
    public void Default_LowestPerishRateFirst_WhateverTheType() {
        Assert.Equal(
            new[] { "somemod:fridge", "chest-east", "storagevessel-red-fired", "trunk-east" },
            Order(new Config(),
                ("trunk-east", 1.0), ("storagevessel-red-fired", 0.85), ("somemod:fridge", 0.2), ("chest-east", 0.3)));
    }

    [Fact]
    public void Default_EqualRate_UsesRecommendedTypeOrder() {
        Assert.Equal(
            new[] { "storagevessel-red-fired", "somemod:cabinet", "trunk-east", "labeledchest-east", "chest-east", "stationarybasket-east" },
            Order(new Config(),
                ("stationarybasket-east", 1.0), ("chest-east", 1.0), ("somemod:cabinet", 1.0),
                ("labeledchest-east", 1.0), ("trunk-east", 1.0), ("storagevessel-red-fired", 1.0)));
    }

    [Fact]
    public void RatesThatDisplayTheSame_CountAsEqual() {
        Assert.Equal(
            new[] { "trunk-east", "chest-east" },
            Order(new Config(), ("chest-east", 0.501), ("trunk-east", 0.502)));
    }

    [Fact]
    public void EqualRank_KeepsOrderOfArrival() {
        Assert.Equal(
            new[] { "chest-west", "chest-east", "chest-north" },
            Order(new Config(), ("chest-west", 1.0), ("chest-east", 1.0), ("chest-north", 1.0)));
    }

    [Fact]
    public void TypeFirst_ListDecides_AndRateSettlesTies() {
        var config = new Config { BestPreservingFirst = false, ContainerOrder = new[] { "chest-*", "storagevessel-*" } };
        Assert.Equal(
            new[] { "chest-west", "chest-east", "storagevessel-red-fired", "trunk-east" },
            Order(config,
                ("trunk-east", 0.1), ("storagevessel-red-fired", 0.2), ("chest-east", 1.0), ("chest-west", 0.9)));
    }

    [Fact]
    public void NullOrder_IsTreatedAsEmpty() {
        Assert.Equal(
            new[] { "chest-east", "trunk-east" },
            Order(new Config { ContainerOrder = null! }, ("trunk-east", 1.0), ("chest-east", 0.5)));
    }

    [Fact]
    public void Insertion_LeavesManualOrderOfOthersIntact() {
        var ranking = new ContainerRanking(new Config());
        var chest = new AssetLocation("chest-east");
        var manual = new[] { 0.5, 1.0, 0.3 }.Select(x => ranking.Rank(chest, x));
        Assert.Equal(1, ranking.InsertionIndex(manual, ranking.Rank(chest, 0.7)));
    }
}
