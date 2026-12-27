using BepInEx.Configuration;

namespace HazardousSkills
{
    internal static partial class HazardousConfig
    {
        public static ConfigEntry<bool> sniping_enabled;
        public static ConfigEntry<bool> scoped_only;
        public static ConfigEntry<float> xp_per_kill;
        public static ConfigEntry<float> minimum_distance;
        public static ConfigEntry<float> aim_recoil;
        public static ConfigEntry<float> prone_recoil;
        public static ConfigEntry<float> breath_bonus;
        public static ConfigEntry<bool> one_breath;
        public static ConfigEntry<float> one_breath_distance;

        public static void BindSniping(ConfigFile config)
        {
            sniping_enabled = config.Bind("Sniping", "Enabled", true, new ConfigDescription("Turns Sniping's effects on or off.", null, new ConfigurationManagerAttributes { Order = 1 }));
            scoped_only = config.Bind("Sniping", "Scoped Weapons Only", true, "Perks and XP need a magnified scope.");
            xp_per_kill = config.Bind("Sniping", "XP Per Kill", 2f, new ConfigDescription("XP for a kill at the minimum distance.", new AcceptableValueRange<float>(0f, 20f)));
            minimum_distance = config.Bind("Sniping", "Minimum Distance", 50f, new ConfigDescription("Closest kill that earns XP, in meters.", new AcceptableValueRange<float>(0f, 300f)));
            aim_recoil = config.Bind("Sniping", "Braced Aim", 15f, new ConfigDescription("Percent less recoil while aiming at level 50.", new AcceptableValueRange<float>(0f, 100f)));
            prone_recoil = config.Bind("Sniping", "Prone Marksman", 15f, new ConfigDescription("Extra percent less recoil while prone at level 50.", new AcceptableValueRange<float>(0f, 100f)));
            breath_bonus = config.Bind("Sniping", "Controlled Breathing", 30f, new ConfigDescription("Percent longer breath hold at level 50.", new AcceptableValueRange<float>(0f, 200f)));
            one_breath = config.Bind("Sniping", "One Breath", true, "Elite perk for long kills while holding your breath.");
            one_breath_distance = config.Bind("Sniping", "One Breath Distance", 100f, new ConfigDescription("Shortest kill that triggers One Breath, in meters.", new AcceptableValueRange<float>(0f, 500f)));
        }
    }
}