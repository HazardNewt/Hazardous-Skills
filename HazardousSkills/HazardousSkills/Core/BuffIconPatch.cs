using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;
using UnityEngine.UI;

namespace HazardousSkills
{
    internal class BuffIconPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BuffIcon), nameof(BuffIcon.Show));
        }

        [PatchPostfix]
        [HarmonyPriority(Priority.Low)]
        public static void Postfix(BuffIcon __instance, SkillManager.Buff buff, Image ____icon)
        {
            HazardSkill definition = HazardSkill.FindByBuff(buff);

            if (definition == null)
                return;

            __instance.gameObject.SetActive(definition.ShowsBuff((int)buff.Id));

            Sprite sprite = SkillIconPatch.LoadSprite(definition.Icon);

            if (sprite != null)
                ____icon.sprite = sprite;
        }
    }
}