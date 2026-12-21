using System.IO;
using BepInEx;
using HarmonyLib;
using PluginConfig.API;
using PluginConfig.API.Decorators;
using PluginConfig.API.Fields;
using UltraMagnet.Patches;

namespace UltraMagnet;

[BepInPlugin(PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("com.eternalUnion.pluginConfigurator", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BaseUnityPlugin
{
    public const string PLUGIN_GUID = "ostia.UltraMagnet";

    public static bool CannonballMagnetEnabled = true;
    public static bool CoinMagnetEnabled = true;
    public static bool ProjectileMagnetEnabled = true;
    public static bool HarpoonMagnetEnabled = true;
    public static bool GrenadeMagnetEnabled = true;
    public static bool RocketMagnetEnabled = true;
    public static bool MagnetMagnetEnabled = true;

    public static bool UnbreakableEnabled = true;
    public static bool InfiniteDurationEnabled = false;
    public static float MagnetRadius = 1000f;
    public static float SpinningAngle = 80f;

    private static readonly Harmony Harmony = new(PLUGIN_GUID);

    private void Awake()
    {
        Harmony.PatchAll(typeof(MagnetPatch));
        Harmony.PatchAll(typeof(BreakablePatch));
        Harmony.PatchAll(typeof(ObjectPatches));
        MagnetPatch.PatchRocketCapture(Harmony);

        if (BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("com.eternalUnion.pluginConfigurator"))
        {
            ConfigSetup.Init();
        }
    }
}

internal static class ConfigSetup
{
    internal static void Init()
    {
        var config = PluginConfigurator.Create(MyPluginInfo.PLUGIN_NAME, Plugin.PLUGIN_GUID);

        string iconPath = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? string.Empty, "icon.png");
        if (File.Exists(iconPath))
        {
            config.SetIconWithURL($"file://{iconPath}");
        }

        new ConfigHeader(config.rootPanel, "Affected Objects");
        var cannonball = new BoolField(config.rootPanel, "Cannonball", "cannonballPatchPanel", true);
        var coin = new BoolField(config.rootPanel, "Coin", "coinPatchPanel", true);
        var projectile = new BoolField(config.rootPanel, "Projectile", "projectilePatchPanel", true);
        var harpoon = new BoolField(config.rootPanel, "Screwdriver / Harpoon", "harpoonPatchPanel", true);
        var grenade = new BoolField(config.rootPanel, "Core Eject Grenade", "grenadePatchPanel", true);
        var rocket = new BoolField(config.rootPanel, "Rocket", "rocketPatchPanel", true);
        var magnet = new BoolField(config.rootPanel, "Magnet", "magnetPatchPanel", true);

        new ConfigHeader(config.rootPanel, "Magnet Settings");
        var unbreakable = new BoolField(config.rootPanel, "Unbreakable", "unbreakable", true);
        var infiniteDuration = new BoolField(config.rootPanel, "Infinite Duration", "infiniteDuration", false);
        var radius = new FloatField(config.rootPanel, "Radius", "radius", 1000f, 0f, float.MaxValue);
        var spinning = new FloatSliderField(config.rootPanel, "Spinning Angle", "spinning", new(0f, 89f), 80f, 1);

        cannonball.onValueChange += e => Plugin.CannonballMagnetEnabled = e.value;
        coin.onValueChange += e => Plugin.CoinMagnetEnabled = e.value;
        projectile.onValueChange += e => Plugin.ProjectileMagnetEnabled = e.value;
        harpoon.onValueChange += e => Plugin.HarpoonMagnetEnabled = e.value;
        grenade.onValueChange += e => Plugin.GrenadeMagnetEnabled = e.value;
        rocket.onValueChange += e => Plugin.RocketMagnetEnabled = e.value;
        magnet.onValueChange += e => Plugin.MagnetMagnetEnabled = e.value;

        unbreakable.onValueChange += e =>
        {
            Plugin.UnbreakableEnabled = e.value;
            MagnetPatch.ApplySettingsToActiveMagnets();
        };
        infiniteDuration.onValueChange += e => Plugin.InfiniteDurationEnabled = e.value;
        radius.onValueChange += e =>
        {
            Plugin.MagnetRadius = e.value;
            MagnetPatch.ApplySettingsToActiveMagnets();
        };
        spinning.onValueChange += e => Plugin.SpinningAngle = e.newValue;

        Plugin.CannonballMagnetEnabled = cannonball.value;
        Plugin.CoinMagnetEnabled = coin.value;
        Plugin.ProjectileMagnetEnabled = projectile.value;
        Plugin.HarpoonMagnetEnabled = harpoon.value;
        Plugin.GrenadeMagnetEnabled = grenade.value;
        Plugin.RocketMagnetEnabled = rocket.value;
        Plugin.MagnetMagnetEnabled = magnet.value;

        Plugin.UnbreakableEnabled = unbreakable.value;
        Plugin.InfiniteDurationEnabled = infiniteDuration.value;
        Plugin.MagnetRadius = radius.value;
        Plugin.SpinningAngle = spinning.value;
    }
}
