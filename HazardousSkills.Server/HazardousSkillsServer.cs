using System.Globalization;
using System.Reflection;
using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.InRaid;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace HazardousSkills.Server;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.hazardnewt.hazardousskills";
    public string Name { get; init; } = "Hazardous Skills";
    public string Author { get; init; } = "HazardNewt";
    public List<string>? Contributors { get; init; }
    public Version Version { get; init; } = new("1.0.0");
    public Range SptVersion { get; init; } = new("~4.1.0");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } = "MIT";
}

[Injectable(TypePriority = OnLoadOrder.Preload)]
public class HazardousSkillsLoad(LocaleTable locale_table) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellation_token)
    {
        new SkillFadingPatch().Enable();

        // This sets the same English text for every language.
        foreach (var (_, language) in locale_table.Global)
        {
            language.AddTransformer(text =>
            {
                text!["Memory"] = "Memory";
                text["MemoryDescription"] = "Memory is your ability to hold on to what you've learned so far in raid, so hard-won experience doesn't slip away.";
                text["MemoryLevelingUpDescription"] = "Improves by training your Physical and Practical skills.";
                text["HazardMemoryLearning"] = "Increases experience gained by other skills by [{0:0.#%}]";
                text["HazardMemoryFading"] = "Reduces skill fading by [{0:0.#%}]";
                text["HazardMemoryElite"] = "You never forget. Your skills no longer fade";

                text["Sniping"] = "Sniping";
                text["SnipingDescription"] = "Sniping skill reduces recoil when aiming, especially when prone, and allows to hold breath longer.";
                text["SnipingLevelingUpDescription"] = "Improves by killing enemies from long range through a scope.";
                text["HazardSnipingAim"] = "Reduces recoil when aiming by [{0:0.#%}]";
                text["HazardSnipingProne"] = "Reduces recoil further when prone by [{0:0.#%}]";
                text["HazardSnipingBreath"] = "Hold your breath [{0:0.#%}] longer";
                text["HazardSnipingOneBreath"] = "One Breath: a long range kill while holding your breath refills it and nearly removes the next shot's recoil";

                text["NightOps"] = "Night Operations";
                text["NightOpsDescription"] = "Operating at night makes movement easier, and experience grows faster than usual. And, of course, it reflects on the prices of night vision devices.";
                text["NightOpsLevelingUpDescription"] = "Improves by moving and fighting at night.";
                text["HazardNightStamina"] = "Reduces sprint stamina drain at night by [{0:0.#%}]";
                text["HazardNightLearning"] = "Increases skill experience gained at night by [{0:0.#%}]";
                text["HazardNightTrade"] = "Reduces trader prices of night vision devices by [{0:0.#%}]";
                text["HazardNightStalker"] = "Night Stalker: bots must be closer to spot you at night";
                return text;
            });
        }

        return Task.CompletedTask;
    }
}

public static class MemorySettings
{
    // Goes up from the mod's folder to the SPT folder, then into BepInEx.
    private static readonly string config_path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!, "..", "..", "..", "..", "BepInEx", "config", "com.hazardnewt.hazardousskills.cfg"));

    public static Dictionary<string, string> Read(string wanted = "[Memory]")
    {
        var settings = new Dictionary<string, string>();

        if (!File.Exists(config_path))
            return settings;

        var section = "";

        foreach (var line in File.ReadAllLines(config_path))
        {
            if (line.StartsWith('['))
                section = line.Trim();

            var parts = line.Split('=', 2);

            if (section == wanted && !line.StartsWith('#') && parts.Length == 2)
                settings[parts[0].Trim()] = parts[1].Trim();
        }

        return settings;
    }

    public static bool GetBool(Dictionary<string, string> settings, string key, bool fallback)
    {
        return settings.TryGetValue(key, out var text) && bool.TryParse(text, out var value) ? value : fallback;
    }

    public static double GetNumber(Dictionary<string, string> settings, string key, double fallback)
    {
        return settings.TryGetValue(key, out var text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    }
}

public class SkillFadingPatch : AbstractPatch
{
    // Progress from the start of each player's raid, kept across map transits.
    private static readonly Dictionary<MongoId, Dictionary<SkillTypes, double>> raid_starts = new();

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(LocationLifecycleService), "HandlePostRaidPmc");
    }

    [PatchPrefix]
    public static void Prefix(MongoId sessionId, SptProfile fullServerProfile)
    {
        var profile_skills = fullServerProfile.CharacterData?.PmcData?.Skills;

        if (profile_skills == null || raid_starts.ContainsKey(sessionId))
            return;

        var start = new Dictionary<SkillTypes, double>();

        foreach (var skill in profile_skills.Common)
            start[skill.Id] = skill.Progress;

        raid_starts[sessionId] = start;
    }

    [PatchPostfix]
    public static void Postfix(MongoId sessionId, SptProfile fullServerProfile, bool isTransfer)
    {
        // The raid isn't over yet when moving to another map.
        if (isTransfer || !raid_starts.Remove(sessionId, out var start))
            return;

        var profile_skills = fullServerProfile.CharacterData?.PmcData?.Skills;

        if (profile_skills == null)
            return;

        var settings = MemorySettings.Read();
        var skills = profile_skills.Common.ToList();
        var level = Fading.MemoryLevel(skills);

        foreach (var skill in skills)
        {
            if (!start.TryGetValue(skill.Id, out var before) || skill.Progress > before + 0.001)
                continue;

            skill.Progress = Fading.After(skill, level, settings);
        }

        profile_skills.Common = skills;
    }
}