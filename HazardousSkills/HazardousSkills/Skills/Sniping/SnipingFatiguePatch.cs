using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    // The game's fatigue leaves almost no XP for another kill within a few minutes, so Sniping skips it.
    internal class SnipingFatiguePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Skill), nameof(Skill.UseEffectiveness));

        [PatchPrefix]
        public static bool Prefix(Skill __instance, float __0, ref float __result)
        {
            if (__instance.Id != (ESkillId)31) return true;

            __result = __0;
            return false;
        }
    }
}