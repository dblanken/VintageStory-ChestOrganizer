using System;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ChestOrganizerPerish;

public class Config {
    public const string FileName = Main.ID + ".json";

    // True: the containers that keep food the longest come first, and ContainerOrder only settles ties.
    // False: ContainerOrder decides, and how well they keep food settles ties.
    public bool BestPreservingFirst = true;

    // True: containers that have been dragged to another place stay there the next time they are opened.
    // Each world has its own file in the folder chestorganizerperish, delete it to go back to the automatic order.
    public bool RememberManualOrder = true;

    // Block codes, first to last. Codes from mods need their domain, as in "somemod:fridge-*".
    // "*" is the place of every container that no other entry matches.
    // An array, since Json.NET would append to the default entries of a list.
    public string[] ContainerOrder = {
        "storagevessel-*",
        "*",
        "trunk-*",
        "labeledchest-*",
        "chest-*",
        "stationarybasket-*",
    };

    public static Config Load(ICoreClientAPI api, ILogger logger) {
        try {
            var config = api.LoadModConfig<Config>(FileName);
            if (config == null) {
                config = new Config();
                api.StoreModConfig(config, FileName);
            }
            return config;
        } catch (Exception e) {
            // Leave the file alone, so that a typo does not cost the user their settings.
            logger.Error($"Could not load {FileName}, using the default settings.");
            logger.Error(e);
            return new Config();
        }
    }
}
