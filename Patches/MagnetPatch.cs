using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace UltraMagnet.Patches;

[HarmonyPatch]
public static class MagnetPatch
{
    private sealed class OriginalMagnetState
    {
        public float MaxWeight;
    }

    private const float UnbreakableWeightLimit = 1e9f;

    private static readonly ConditionalWeakTable<Magnet, OriginalMagnetState> MagnetStates = new();
    private static readonly ConditionalWeakTable<TimeBomb, Magnet> MagnetTimeBombs = new();

    private static readonly MethodInfo GrenadeMagnetCaughtMethod =
        AccessTools.Method(typeof(Grenade), "MagnetCaught");

    private static readonly FieldInfo LegacyGrenadeMagnetsField =
        AccessTools.Field(typeof(Grenade), "magnets");

    private static readonly FieldInfo LegacyGrenadeLatestMagnetField =
        AccessTools.Field(typeof(Grenade), "latestEnemyMagnet");

    internal static void PatchRocketCapture(Harmony harmony)
    {
        MethodInfo handleEnter = AccessTools.Method(typeof(Magnet), "HandleEnter");
        if (handleEnter != null && GrenadeMagnetCaughtMethod != null)
        {
            harmony.Patch(
                handleEnter,
                postfix: new HarmonyMethod(typeof(MagnetPatch), nameof(Postfix_HandleEnter)));
        }
        else
        {
            MethodInfo onTriggerEnter = AccessTools.Method(typeof(Magnet), "OnTriggerEnter", new[] { typeof(Collider) });
            if (onTriggerEnter != null)
            {
                harmony.Patch(
                    onTriggerEnter,
                    postfix: new HarmonyMethod(typeof(MagnetPatch), nameof(Postfix_LegacyOnTriggerEnter)));
            }
        }
    }

    internal static void ApplySettingsToActiveMagnets()
    {
        ObjectTracker tracker = MonoSingleton<ObjectTracker>.Instance;
        if (tracker == null || tracker.magnetList == null)
        {
            return;
        }

        foreach (Magnet magnet in tracker.magnetList)
        {
            if (magnet != null)
            {
                ApplySettings(magnet);
            }
        }
    }

    private static void ApplySettings(Magnet magnet)
    {
        if (magnet == null)
        {
            return;
        }

        OriginalMagnetState state = MagnetStates.GetValue(magnet, m => new OriginalMagnetState { MaxWeight = m.maxWeight });
        magnet.maxWeight = Plugin.UnbreakableEnabled ? UnbreakableWeightLimit : state.MaxWeight;

        SphereCollider col = magnet.col != null ? magnet.col : magnet.GetComponent<SphereCollider>();
        if (col != null)
        {
            col.radius = Mathf.Max(0f, Plugin.MagnetRadius);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Magnet), "Start")]
    private static void Prefix_Start(Magnet __instance)
    {
        ApplySettings(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Magnet), "Start")]
    private static void Postfix_Start(Magnet __instance)
    {
        if (__instance.tb != null)
        {
            MagnetTimeBombs.Remove(__instance.tb);
            MagnetTimeBombs.Add(__instance.tb, __instance);
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Magnet), nameof(Magnet.DamageMagnet))]
    private static bool Prefix_DamageMagnet()
    {
        return !Plugin.UnbreakableEnabled;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(TimeBomb), "Update")]
    private static void Prefix_TimeBombUpdate(TimeBomb __instance)
    {
        if (!Plugin.InfiniteDurationEnabled || !__instance.activated)
        {
            return;
        }

        if (MagnetTimeBombs.TryGetValue(__instance, out Magnet mag) && mag != null && __instance.timer < 10f)
        {
            __instance.timer = 10f;
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Harpoon), "MasterDestroy")]
    private static bool Prefix_HarpoonMasterDestroy(Harpoon __instance)
    {
        if (Plugin.InfiniteDurationEnabled && !__instance.drill && (__instance.magnet != null || __instance.GetComponentInChildren<Magnet>() != null))
        {
            return false;
        }

        return true;
    }

    private static void Postfix_HandleEnter(Magnet __instance, Rigidbody rb, object info)
    {
        if (!Plugin.RocketMagnetEnabled || __instance == null || rb == null || info == null)
        {
            return;
        }

        if (!rb.TryGetComponent<Grenade>(out Grenade grenade) || !grenade.rocket)
        {
            return;
        }

        if (__instance.rockets.Contains(rb))
        {
            return;
        }

        GrenadeMagnetCaughtMethod?.Invoke(grenade, new[] { info });
        __instance.rockets.Add(rb);
    }

    private static void Postfix_LegacyOnTriggerEnter(Magnet __instance, Collider other)
    {
        if (!Plugin.RocketMagnetEnabled || __instance == null || other == null)
        {
            return;
        }

        if (other.gameObject.layer != 14 || !other.gameObject.CompareTag("Metal"))
        {
            return;
        }

        Rigidbody rb = other.attachedRigidbody;
        if (rb == null || __instance.rockets.Contains(rb))
        {
            return;
        }

        if (!rb.TryGetComponent<Grenade>(out Grenade grenade) || !grenade.rocket)
        {
            return;
        }

        if (LegacyGrenadeMagnetsField?.GetValue(grenade) is IList magnetsList && !magnetsList.Contains(__instance))
        {
            magnetsList.Add(__instance);
        }

        if (LegacyGrenadeLatestMagnetField != null && LegacyGrenadeLatestMagnetField.FieldType == typeof(Magnet))
        {
            LegacyGrenadeLatestMagnetField.SetValue(grenade, __instance);
        }

        __instance.rockets.Add(rb);
    }
}

[HarmonyPatch]
public static class BreakablePatch
{
    [HarmonyTargetMethod]
    private static MethodBase TargetMethod()
    {
        return AccessTools.Method(typeof(Breakable), nameof(Breakable.Break), new[] { typeof(float) })
            ?? AccessTools.Method(typeof(Breakable), nameof(Breakable.Break), Type.EmptyTypes);
    }

    [HarmonyPrefix]
    private static bool Prefix_Break(Breakable __instance)
    {
        if (!Plugin.UnbreakableEnabled || __instance == null)
        {
            return true;
        }

        Harpoon harpoon = __instance.GetComponentInParent<Harpoon>();
        return !(harpoon != null && !harpoon.drill);
    }
}
