using System.Linq;
using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal class SkillPanelPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SkillPanel), nameof(SkillPanel.Show));
        }

        [PatchPostfix]
        public static void Postfix(SkillPanel __instance, Skill skill)
        {
            HazardSkill definition = HazardSkill.all.FirstOrDefault(entry => entry.Id == skill.Id);

            if (definition != null)
                __instance.gameObject.SetActive(definition.IsEnabled);
        }
    }
}