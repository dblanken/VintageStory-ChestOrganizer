using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Util;

namespace ChestOrganizerPerish;

internal readonly record struct ContainerRank(double PerishRate, int TypeIndex);

internal class ContainerRanking : IComparer<ContainerRank> {
    private const string Unlisted = "*";

    private readonly bool bestPreservingFirst;
    private readonly AssetLocation[] patterns;
    private readonly int unlistedIndex;

    public ContainerRanking(Config config) {
        bestPreservingFirst = config.BestPreservingFirst;
        var order = config.ContainerOrder ?? Array.Empty<string>();
        patterns = order
            .Select(x => (x == Unlisted) ? null : new AssetLocation(x))
            .ToArray();
        int index = Array.IndexOf(order, Unlisted);
        unlistedIndex = (index >= 0) ? index : order.Length;
    }

    // Rounded like the perish speed in the block info, so that containers which
    // look equally good to the player also count as equal.
    public ContainerRank Rank(AssetLocation code, double perishRate) 
        => new(Math.Round(perishRate, 2), TypeIndex(code));

    public int Compare(ContainerRank x, ContainerRank y) {
        int rate = x.PerishRate.CompareTo(y.PerishRate);
        int type = x.TypeIndex.CompareTo(y.TypeIndex);
        var (first, second) = bestPreservingFirst ? (rate, type) : (type, rate);
        return (first != 0) ? first : second;
    }

    // Goes before the first one that is worse, which leaves any manual order of the others intact.
    public int InsertionIndex(IEnumerable<ContainerRank> existing, ContainerRank added) 
        => existing.TakeWhile(x => Compare(x, added) <= 0).Count();

    private int TypeIndex(AssetLocation code) {
        int index = Array.FindIndex(patterns, x => x != null && WildcardUtil.Match(x, code));
        return (index >= 0) ? index : unlistedIndex;
    }
}
