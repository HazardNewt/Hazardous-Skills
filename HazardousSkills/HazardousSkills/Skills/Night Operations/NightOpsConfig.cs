using BepInEx.Configuration;

namespace HazardousSkills
{
    internal static partial class HazardousConfig
    {
        public static ConfigEntry<bool> night_stalker;
        public static ConfigEntry<int> stalker_reduction;
        public static ConfigEntry<bool> night_ops_enabled;
        public static ConfigEntry<int> night_start;
        public static ConfigEntry<int> night_end;
        public static ConfigEntry<int> meters_per_point;
        public static ConfigEntry<int> night_kill_points;
        public static ConfigEntry<int> stamina_saving;
        public static ConfigEntry<int> night_xp_bonus;
        public static ConfigEntry<int> price_discount;

        public static void BindNightOps(ConfigFile config)
        {
            night_ops_enabled = config.Bind("Night Operations", "Enabled", true, new ConfigDescription("Turn Night Operations on or off.", null, new ConfigurationManagerAttributes { Order = 1 }));
            night_stalker = config.Bind("Night Operations", "Night Stalker", true, "Elite: bots must be closer to spot you at night.");
            stalker_reduction = config.Bind("Night Operations", "Spotting distance reduction (%)", 25, new ConfigDescription("How much closer bots need to be.", new AcceptableValueRange<int>(0, 75)));
            night_start = config.Bind("Night Operations", "Night starts (hour)", 22, new ConfigDescription("Raid hour when night begins.", new AcceptableValueRange<int>(0, 23)));
            night_end = config.Bind("Night Operations", "Night ends (hour)", 6, new ConfigDescription("Raid hour when night ends.", new AcceptableValueRange<int>(0, 23)));
            meters_per_point = config.Bind("Night Operations", "Meters per point", 50, new ConfigDescription("Distance moved at night for one skill point.", new AcceptableValueRange<int>(10, 500)));
            night_kill_points = config.Bind("Night Operations", "Points per night kill", 3, new ConfigDescription("Skill points for a kill at night.", new AcceptableValueRange<int>(0, 25)));
            stamina_saving = config.Bind("Night Operations", "Sprint stamina saved (%)", 30, new ConfigDescription("Saved at level 50.", new AcceptableValueRange<int>(0, 75)));
            night_xp_bonus = config.Bind("Night Operations", "Night XP bonus (%)", 30, new ConfigDescription("Bonus at level 50.", new AcceptableValueRange<int>(0, 100)));
            price_discount = config.Bind("Night Operations", "Night vision discount (%)", 20, new ConfigDescription("Trader discount at level 50.", new AcceptableValueRange<int>(0, 50)));
        }
    }
}