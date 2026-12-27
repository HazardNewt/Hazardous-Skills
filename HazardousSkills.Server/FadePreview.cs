using System.Text.Json.Serialization;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Utils;

namespace HazardousSkills.Server;

public record FadePreviewRequest : IRequestData
{
    // The game's own points by skill name, sent during a PMC raid.
    [JsonPropertyName("skills")]
    public Dictionary<string, double>? Skills { get; set; }
}

public static class Fading
{
    public static int MemoryLevel(IEnumerable<CommonSkill> skills)
    {
        var memory = skills.FirstOrDefault(skill => skill.Id == SkillTypes.Memory);
        return memory == null ? 0 : (int)(memory.Progress / 100);
    }

    public static double After(CommonSkill skill, int level, Dictionary<string, string> settings) => After(skill.Id, skill.Progress, level, settings);

    // Returns the points a skill has left after a raid without training it.
    public static double After(SkillTypes id, double progress, int level, Dictionary<string, string> settings)
    {
        if (id == SkillTypes.Sniping && !MemorySettings.GetBool(MemorySettings.Read("[Sniping]"), "Enabled", true)) return progress;
        if (id == SkillTypes.NightOps && !MemorySettings.GetBool(MemorySettings.Read("[Night Operations]"), "Enabled", true)) return progress;
        if (!MemorySettings.GetBool(settings, "Enabled", true) || !MemorySettings.GetBool(settings, "Fading Enabled", true)) return progress;
        if (id == SkillTypes.Memory || progress >= 5100) return progress;
        if (level >= 51 && MemorySettings.GetBool(settings, "Elite Never Forgets", true)) return progress;

        var reduction = Math.Min(level, 50) / 50.0 * MemorySettings.GetNumber(settings, "Max Fade Reduction", 50) / 100.0;
        var loss = MemorySettings.GetNumber(settings, "Fade Per Raid", 2) * (1.0 - reduction);
        var lowest = MemorySettings.GetBool(settings, "Fading Can Drop Levels", false) ? 0 : Math.Floor(progress / 100) * 100;
        return Math.Max(lowest, progress - loss);
    }
}

[Injectable]
public class HazardousFadeRouter(JsonUtil jsonUtil, ProfileHelper profileHelper) : StaticRouter(jsonUtil,
[
    new RouteAction<FadePreviewRequest>("/hazardousskills/fadepreview", (url, info, sessionId, output, cancellationToken) =>
    {
        var profile = profileHelper.GetPmcProfile(sessionId);
        if (profile?.Skills == null) return new ValueTask<string>("No profile.");

        // Use the game's points where it sent them, without changing the saved profile.
        var skills = profile.Skills.Common.Select(skill => (skill.Id, Progress: info.Skills != null && info.Skills.TryGetValue(skill.Id.ToString(), out var live) ? live : skill.Progress)).ToList();
        var level = (int)(skills.FirstOrDefault(skill => skill.Id == SkillTypes.Memory).Progress / 100);
        var settings = MemorySettings.Read();
        var fading = skills.Where(skill => Fading.After(skill.Id, skill.Progress, level, settings) < skill.Progress).ToList();
        var lines = fading.Take(8).Select(skill => $"{skill.Id}: {skill.Progress:0.00} would become {Fading.After(skill.Id, skill.Progress, level, settings):0.00}");
        var source = info.Skills == null ? "saved profile" : "this raid";
        return new ValueTask<string>($"Fade preview at Memory {level} ({source}): {fading.Count} skills would lose points.\n{string.Join("\n", lines)}");
    })
]);