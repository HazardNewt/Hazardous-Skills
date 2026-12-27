using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Utils;
using System.Text.Json.Serialization;

namespace HazardousSkills.Server;

public record SetSkillRequest : IRequestData
{
    [JsonPropertyName("skill")]
    public int Skill { get; set; }

    [JsonPropertyName("points")]
    public int Points { get; set; }
}

[Injectable]
public class HazardousDebugRouter(JsonUtil jsonUtil, ProfileHelper profileHelper, SaveServer saveServer) : StaticRouter(jsonUtil,
[
    new RouteAction<SetSkillRequest>("/hazardousskills/setskill", async (url, info, sessionId, output, cancellationToken) =>
    {
        var profile = profileHelper.GetPmcProfile(sessionId);
        if (profile?.Skills == null) return "no profile";

        var id = (SkillTypes)info.Skill;
        var skills = profile.Skills.Common.ToList();
        var skill = skills.FirstOrDefault(entry => entry.Id == id);
        if (skill == null)
        {
            skill = new CommonSkill { Id = id };
            skills.Add(skill);
            profile.Skills.Common = skills;
        }

        skill.Progress = Math.Clamp(info.Points, 0, 5100);
        await saveServer.SaveProfileAsync(sessionId, cancellationToken);
        return "ok";
    })
]);