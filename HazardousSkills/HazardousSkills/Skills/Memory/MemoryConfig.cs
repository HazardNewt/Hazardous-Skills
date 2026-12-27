using BepInEx.Configuration;

namespace HazardousSkills
{
    internal static partial class HazardousConfig
    {
        public static ConfigEntry<bool> enabled;
        public static ConfigEntry<float> leveling_rate;
        public static ConfigEntry<float> max_bonus;
        public static ConfigEntry<bool> fading_enabled;
        public static ConfigEntry<float> fade_per_raid;
        public static ConfigEntry<float> max_reduction;
        public static ConfigEntry<bool> elite_never_forgets;
        public static ConfigEntry<bool> can_drop_levels;

        public static void BindMemory(ConfigFile config)
        {
            enabled = config.Bind("Memory", "Enabled", true, new ConfigDescription("Turns all of Memory's effects on or off.", null, new ConfigurationManagerAttributes { Order = 1 }));
            leveling_rate = config.Bind("Memory", "Leveling Rate", 0.08f, new ConfigDescription("Memory XP earned per point of Physical and Practical XP.", new AcceptableValueRange<float>(0f, 1f)));
            max_bonus = config.Bind("Memory", "Max XP Bonus", 25f, new ConfigDescription("Percent XP boost to other skills at level 50.", new AcceptableValueRange<float>(0f, 200f)));
            fading_enabled = config.Bind("Memory", "Fading Enabled", true, "Unused skills lose progress after each raid.");
            fade_per_raid = config.Bind("Memory", "Fade Per Raid", 2f, new ConfigDescription("Points lost per raid, where 100 is one level.", new AcceptableValueRange<float>(0f, 100f)));
            max_reduction = config.Bind("Memory", "Max Fade Reduction", 50f, new ConfigDescription("Percent less fading at level 50.", new AcceptableValueRange<float>(0f, 100f)));
            elite_never_forgets = config.Bind("Memory", "Elite Never Forgets", true, "No fading at all once Memory is elite.");
            can_drop_levels = config.Bind("Memory", "Fading Can Drop Levels", false, "Lets fading take skills down a level.");
        }
    }
}