using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ChestOrganizerPerish;

// Remembers the order the player has dragged containers into, separately for each world.
internal class ManualOrder {
    private readonly ICoreClientAPI api;
    private readonly ILogger logger;
    private string[] saved;

    public ManualOrder(ICoreClientAPI api, ILogger logger) {
        this.api = api;
        this.logger = logger;
    }

    public IReadOnlyList<string> Saved 
        => saved ??= Load();

    // The identifier comes from the server, so it must not be able to point to another folder.
    private string FileName 
        => $"{Main.ID}/order-{string.Concat((api.World.SavegameIdentifier ?? "").Where(x => char.IsAsciiLetterOrDigit(x) || x == '-'))}.json";

    public static string Key(BlockPos pos) 
        => $"{pos.X},{pos.InternalY},{pos.Z}";

    public void Save(IReadOnlyList<string> current) {
        saved = Merge(Saved, current);
        try {
            api.StoreModConfig(saved, FileName);
        } catch (Exception e) {
            // The order still applies until the game is closed.
            logger.Error($"Could not save the order of containers to {FileName}.");
            logger.Error(e);
        }
    }

    private string[] Load() {
        try {
            return api.LoadModConfig<string[]>(FileName) ?? Array.Empty<string>();
        } catch (Exception e) {
            logger.Error($"Could not load the order of containers from {FileName}, using the automatic order.");
            logger.Error(e);
            return Array.Empty<string>();
        }
    }

    // Containers that are not open right now keep their place among the others.
    public static string[] Merge(IReadOnlyList<string> saved, IReadOnlyList<string> current) {
        var known = current.Intersect(saved).ToHashSet();
        var reordered = new Queue<string>(current.Where(known.Contains));
        var result = saved
            .Select(x => known.Contains(x) ? reordered.Dequeue() : x)
            .ToList();

        for (int i = 0; i < current.Count; i++) {
            if (known.Contains(current[i])) continue;
            int next = result.FindIndex(known.Contains);
            int index = (i > 0) ? result.IndexOf(current[i - 1]) + 1
                      : (next >= 0) ? next
                      : result.Count;
            result.Insert(index, current[i]);
        }
        return result.ToArray();
    }

    // Containers the player has never arranged are fitted in among the others by rank.
    public static List<T> Arrange<T>(IReadOnlyList<string> saved, IEnumerable<T> items, System.Func<T, string> key, System.Func<IEnumerable<T>, T, int> insertionIndex) {
        var places = saved
            .Select((x, i) => (x, i))
            .ToDictionary(x => x.x, x => x.i);
        var groups = items.ToLookup(x => places.ContainsKey(key(x)));
        var result = groups[true]
            .OrderBy(x => places[key(x)])
            .ToList();
        foreach (var item in groups[false]) {
            result.Insert(insertionIndex(result, item), item);
        }
        return result;
    }
}
