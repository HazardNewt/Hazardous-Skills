using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal class SnipingKillPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(BaseStatisticsManager), "OnEnemyKill");
        }

        [PatchPostfix]
        public static void Postfix(BaseStatisticsManager __instance, float distance, EBodyPart bodyPart)
        {
            if (__instance.Player != null && __instance.Player.IsYourPlayer)
                Sniping.OnKill(__instance.Player, distance, bodyPart);
        }
    }
}