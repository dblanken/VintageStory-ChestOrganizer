using HarmonyLib;
using System;
using System.Reflection;

namespace ChestOrganizerPerish;

// Chest Organizer is only accessed by reflection, so that this mod does not need
// to be rebuilt for each of its releases.
internal static class Reflect {
    public static Type FindType(string name) 
        => Require(AccessTools.TypeByName("ChestOrganizer." + name), name);

    public static MethodInfo FindMethod(Type type, string name, params Type[] args) 
        => Require(AccessTools.Method(type, name, args), $"{type.Name}.{name}");

    public static FieldInfo FindField(Type type, string name) 
        => Require(AccessTools.Field(type, name), $"{type.Name}.{name}");

    public static T Require<T>(T member, string name) where T : class 
        => member ?? throw new MissingMemberException($"Could not find {name} in Chest Organizer.");
}
