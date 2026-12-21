using HarmonyLib;
using UltraMagnet.Scripts;
using UnityEngine;

namespace UltraMagnet.Patches;

[HarmonyPatch]
public static class ObjectPatches
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Coin), "Start")]
    private static void Postfix_CoinStart(Coin __instance)
    {
        var orbiter = __instance.GetOrAddComponent<MagnetOrbiter>();
        orbiter.kind = OrbiterKind.Coin;
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(Coin), nameof(Coin.GetDeleted))]
    private static void Prefix_CoinGetDeleted(Coin __instance)
    {
        if (__instance.TryGetComponent<MagnetOrbiter>(out var orbiter))
        {
            orbiter.ReleaseFromMagnet(restoreGravity: true, rescheduleCoinDelete: false);
            orbiter.enabled = false;
            Object.Destroy(orbiter);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Cannonball), "Start")]
    private static void Postfix_CannonballStart(Cannonball __instance)
    {
        var orbiter = __instance.GetOrAddComponent<MagnetOrbiter>();
        orbiter.kind = OrbiterKind.Cannonball;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Grenade), "Start")]
    private static void Postfix_GrenadeStart(Grenade __instance)
    {
        if (!__instance.rocket)
        {
            var orbiter = __instance.GetOrAddComponent<MagnetOrbiter>();
            orbiter.kind = OrbiterKind.Grenade;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Projectile), "Start")]
    private static void Postfix_ProjectileStart(Projectile __instance)
    {
        if (!__instance.decorative)
        {
            var orbiter = __instance.GetOrAddComponent<MagnetOrbiter>();
            orbiter.kind = OrbiterKind.Projectile;
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Harpoon), "Start")]
    private static void Postfix_HarpoonStart(Harpoon __instance)
    {
        __instance.GetOrAddComponent<MagnetHoming>();
    }
}
