using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal class BuffPanelPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BuffPanel), nameof(BuffPanel.Show));
        }

        [PatchPostfix]
        public static void Postfix(BuffPanel __instance, SkillManager.Buff buff)
        {
            HazardSkill definition = HazardSkill.FindByBuff(buff);

            if (definition != null)
                __instance.gameObject.SetActive(definition.ShowsBuff((int)buff.Id));
        }
    }
}