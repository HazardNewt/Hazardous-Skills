using System.Reflection;
using EFT;
using EFT.Animations.NewRecoil;
using HarmonyLib;
using SPT.Reflection.Patching;
using GameSingleton = Comfort.Common.Singleton<EFT.GameWorld>;

namespace HazardousSkills
{
    internal class SnipingRecoilPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(NewRecoilShotEffect), "AddRecoilForce");
        }

        [PatchPrefix]
        public static void Prefix(NewRecoilShotEffect __instance, ref float incomingForce)
        {
            if (!GameSingleton.Instantiated || GameSingleton.Instance.MainPlayer == null)
                return;

            Player player = GameSingleton.Instance.MainPlayer;
            object controller = AccessTools.Field(typeof(NewRecoilShotEffect), "_firearmController").GetValue(__instance);

            // Bots shoot through this too, so only change your own weapon.
            if (ReferenceEquals(controller, player.HandsController))
                incomingForce *= Sniping.RecoilMultiplier(player);
        }
    }
}