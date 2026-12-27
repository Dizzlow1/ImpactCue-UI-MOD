using System;
using System.Collections.Generic;
using System.Reflection;
using SPTushonka.Reflection.Patching;

namespace Dizzlow.ImpactCue;

internal abstract class ImpactPatch : ModulePatch
{
    private static readonly Dictionary<MethodBase, ImpactPatch> Active = new();
    private MethodBase _target;

    protected sealed override MethodBase GetTargetMethod() => _target;

    internal static bool Install<T>(Type type, string name, params Type[] signature) where T : ImpactPatch, new()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        MethodInfo method = null;
        try
        {
            for (var owner = type; owner != null && method == null; owner = owner.BaseType)
            {
                method = signature.Length == 0
                    ? owner.GetMethod(name, flags | BindingFlags.DeclaredOnly)
                    : owner.GetMethod(name, flags | BindingFlags.DeclaredOnly, null, signature, null);
            }
        }
        catch (AmbiguousMatchException)
        {
            Plugin.Log.LogWarning($"Ambiguous patch target {type.Name}.{name}");
            return false;
        }
        if (method == null)
        {
            Plugin.Log.LogWarning($"Missing {type.Name}.{name}");
            return false;
        }
        return Install<T>(method);
    }

    internal static bool Install<T>(MethodInfo method) where T : ImpactPatch, new()
    {
        if (Active.ContainsKey(method))
            return true;
        try
        {
            var patch = new T { _target = method };
            patch.Enable();
            Active.Add(method, patch);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"{method.DeclaringType?.Name}.{method.Name}: {ex.GetBaseException().Message}");
            return false;
        }
    }

    internal static void Release()
    {
        foreach (var patch in Active.Values)
        {
            try { patch.Disable(); }
            catch (Exception ex) { Plugin.Log?.LogWarning(ex.Message); }
        }
        Active.Clear();
    }
}
