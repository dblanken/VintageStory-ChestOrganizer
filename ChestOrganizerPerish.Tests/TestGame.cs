using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using HarmonyLib;
using Newtonsoft.Json;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace ChestOrganizerPerish.Tests;

internal static class GameAssemblies {
    [ModuleInitializer]
    internal static void Resolve() {
        string game = Environment.GetEnvironmentVariable("VINTAGE_STORY")
            ?? throw new InvalidOperationException("VINTAGE_STORY must point to the game folder.");
        AssemblyLoadContext.Default.Resolving += (context, name) => new[] { "", "Lib", "Mods" }
            .Select(x => Path.Combine(game, x, name.Name + ".dll"))
            .Where(File.Exists)
            .Select(context.LoadFromAssemblyPath)
            .FirstOrDefault();
    }
}

// Interface members return what has been set up for them, or otherwise the default value.
public class Fake : DispatchProxy {
    private readonly Dictionary<string, System.Func<MethodInfo, object?[], object?>> members = new();

    public static T Create<T>(params (string Name, object? Value)[] values) where T : class {
        var res = Create<T, Fake>();
        foreach (var (name, value) in values) Set(res, name, (_, _) => value);
        return res;
    }

    public static void Set(object fake, string name, System.Func<MethodInfo, object?[], object?> member) 
        => ((Fake) fake).members[name] = member;

    protected override object? Invoke(MethodInfo? method, object?[]? args) {
        if (members.TryGetValue(method!.Name, out var member)) return member(method, args!);
        var type = method.ReturnType;
        return (type.IsValueType && type != typeof(void)) ? Activator.CreateInstance(type) : null;
    }
}

// Just enough of a client for real items, crocks and inventories to work.
internal class TestGame {
    public const double Now = 1000.0;
    public const float FreshHours = 1000f;
    public const float SpoilHours = 100f;

    private readonly List<CollectibleObject> collectibles = new();

    public readonly ICoreClientAPI Api;
    public readonly ILogger Logger;
    public readonly Dictionary<string, string> Files = new();
    public string World = "world";
    public int Errors = 0;

    public readonly Item Grain, Fruit, Stone;
    public readonly BlockCrock Crock;

    public TestGame(bool withFood = true) {
        var calendar = Fake.Create<IClientGameCalendar>(
            ("get_TotalHours", Now), ("get_HoursPerDay", 24f), ("get_DaysPerYear", 108));
        var world = Fake.Create<IClientWorldAccessor>(
            ("get_Calendar", calendar), ("get_Side", EnumAppSide.Client), ("get_Rand", new Random(1)), ("get_Collectibles", collectibles));
        Fake.Set(world, "get_SavegameIdentifier", (_, _) => World);
        Fake.Set(world, "GetItem", (_, args) => collectibles.OfType<Item>().FirstOrDefault(x => x.Id == (int) args[0]!));

        Api = Fake.Create<ICoreClientAPI>(
            ("get_World", world), ("get_Side", EnumAppSide.Client), ("get_ClassRegistry", Fake.Create<IClassRegistryAPI>()));
        Fake.Set(world, "get_Api", (_, _) => Api);
        Fake.Set(Api, "LoadModConfig", (method, args) => Files.TryGetValue((string) args[0]!, out var json)
            ? JsonConvert.DeserializeObject(json, method.ReturnType)
            : null);
        Fake.Set(Api, "StoreModConfig", (_, args) => {
            Files[(string) args[1]!] = JsonConvert.SerializeObject(args[0]);
            return null;
        });

        Logger = Fake.Create<ILogger>();
        Fake.Set(Logger, "Error", (_, _) => { Errors++; return null; });

        Stone = AddItem("stone", null);
        Grain = AddItem("grain", withFood ? EnumFoodCategory.Grain : null);
        Fruit = AddItem("fruit", withFood ? EnumFoodCategory.Fruit : null);
        foreach (var category in new[] { EnumFoodCategory.Vegetable, EnumFoodCategory.Protein, EnumFoodCategory.Dairy }) {
            AddItem(category.ToString().ToLower(), withFood ? category : null);
        }
        Crock = WithApi(new BlockCrock { Code = new AssetLocation("crock"), BlockId = 1 });
    }

    private T WithApi<T>(T item) where T : CollectibleObject {
        AccessTools.Field(typeof(CollectibleObject), "api").SetValue(item, Api);
        return item;
    }

    private Item AddItem(string code, EnumFoodCategory? food) {
        var item = WithApi(new Item(collectibles.Count + 1) { Code = new AssetLocation(code) });
        if (food != null) {
            item.NutritionProps = new FoodNutritionProperties { FoodCategory = food.Value };
            item.TransitionableProps = new[] {
                new TransitionableProperties {
                    Type = EnumTransitionType.Perish,
                    FreshHours = NatFloat.createUniform(FreshHours, 0f),
                    TransitionHours = NatFloat.createUniform(SpoilHours, 0f),
                }
            };
        }
        collectibles.Add(item);
        return item;
    }

    // Negative when it has started to spoil.
    public static ItemStack Food(Item item, float hoursLeft, double lastUpdated = Now) {
        var state = new TreeAttribute();
        state.SetDouble("createdTotalHours", 0.0);
        state.SetDouble("lastUpdatedTotalHours", lastUpdated);
        state["freshHours"]        = new FloatArrayAttribute(new[] { FreshHours });
        state["transitionHours"]   = new FloatArrayAttribute(new[] { SpoilHours });
        state["transitionedHours"] = new FloatArrayAttribute(new[] { FreshHours - hoursLeft });
        var stack = new ItemStack(item);
        stack.Attributes["transitionstate"] = state;
        return stack;
    }

    public ItemStack CrockWith(ItemStack? content, bool isSealed) {
        var stack = new ItemStack(Crock);
        if (content != null) Crock.SetContents(stack, new[] { content });
        if (isSealed) stack.Attributes.SetBool("sealed", true);
        return stack;
    }

    public InventoryGeneric Inventory(float room, bool vessel, params ItemStack?[] stacks) {
        var inventory = new InventoryGeneric(Math.Max(1, stacks.Length), "test", "1", Api);
        if (vessel) {
            inventory.PerishableFactorByFoodCategory = new() {
                [EnumFoodCategory.Vegetable] = 0.75f,
                [EnumFoodCategory.Grain]     = 0.5f,
            };
        }
        inventory.OnAcquireTransitionSpeed += (_, _, _) => room;
        for (int i = 0; i < stacks.Length; i++) inventory[i].Itemstack = stacks[i];
        return inventory;
    }
}
