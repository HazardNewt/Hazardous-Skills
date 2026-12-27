using EFT;
using EFT.Console.Core;
using EFT.UI;
using HarmonyLib;
using SPT.Common.Http;
using SPT.Reflection.Utils;
using System;
using System.Linq;
using Singleton = Comfort.Common.Singleton<EFT.GameWorld>;

namespace HazardousSkills.Debug
{
    internal class DebugCommands
    {
        public static void Register() => ConsoleScreen.Processor.RegisterCommandGroup<DebugCommands>();

        [ConsoleCommand("hs_set", "", null, "Set a skill's points (0 to 5100).")]
        public static void SetSkill([ConsoleArgument("Memory")] string name, [ConsoleArgument(0)] int points)
        {
            Skill skill = FindSkill(name);
            if (skill == null) return;

            int clamped = Math.Max(0, Math.Min(5100, points));
            skill.SetCurrent(clamped, false);
            ConsoleScreen.Log($"{skill.Id}: level {skill.Level}, {skill.Current} points.");

            // The server saves the profile at the end of a raid, so only save from here when out of raid.
            if (!InRaid())
            {
                NightOps.raid_strength = 0f;
                Save((int)skill.Id, clamped);
            }
        }

        [ConsoleCommand("hs_show", "", null, "Show a skill's level and points.")]
        public static void ShowSkill([ConsoleArgument("Memory")] string name)
        {
            Skill skill = FindSkill(name);
            if (skill != null) ConsoleScreen.Log($"{skill.Id}: level {skill.Level}, {skill.Current} points.");
        }

        [ConsoleCommand("hs_list", "", null, "Show every Hazardous skill.")]
        public static void ListSkills()
        {
            foreach (HazardSkill definition in HazardSkill.all) ShowSkill(definition.Id.ToString());
        }

        private static bool InRaid() => Singleton.Instantiated && Singleton.Instance is not HideoutGameWorld;

        private static Skill FindSkill(string name)
        {
            SkillManager manager = InRaid() ? Singleton.Instance.MainPlayer?.Skills : ClientAppUtils.GetClientApp()?.Session?.Profile?.Skills;
            if (manager == null)
            {
                ConsoleScreen.Log("Your profile isn't loaded yet.");
                return null;
            }

            if (!Enum.TryParse(name, true, out ESkillId id))
            {
                ConsoleScreen.Log($"There is no skill called {name}.");
                return null;
            }

            Skill[] skills = (Skill[])AccessTools.Field(typeof(SkillManager), "Skills").GetValue(manager);
            Skill found = skills.FirstOrDefault(skill => skill.Id == id);
            if (found == null) ConsoleScreen.Log($"Your character doesn't have {name}.");
            return found;
        }

        private static async void Save(int id, int points)
        {
            try
            {
                await RequestHandler.PostJsonAsync("/hazardousskills/setskill", $"{{\"skill\":{id},\"points\":{points}}}");
                ConsoleScreen.Log("Saved to your profile.");
            }
            catch (Exception exception)
            {
                ConsoleScreen.Log($"Couldn't save: {exception.Message}");
            }
        }
    }
}