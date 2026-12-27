using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using System;
using System.Linq;
using System.Reflection;

namespace HazardousSkills
{
    internal class SkillGainPatch : ModulePatch
    {
        // The last line covers Skills Extended's skills.
        private static readonly ESkillId[] training_skills =
        [
            ESkillId.Endurance, ESkillId.Strength, ESkillId.Vitality, ESkillId.Health, ESkillId.StressResistance, ESkillId.Metabolism, ESkillId.Immunity,
            ESkillId.MagDrills, ESkillId.CovertMovement, ESkillId.Search, ESkillId.Surgery, ESkillId.TroubleShooting, ESkillId.LightVests, ESkillId.HeavyVests, ESkillId.WeaponTreatment, ESkillId.HideoutManagement, ESkillId.Crafting,
            ESkillId.FirstAid, ESkillId.FieldMedicine, ESkillId.ProneMovement, ESkillId.Lockpicking, ESkillId.SilentOps, (ESkillId)200, (ESkillId)201
        ];

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(Skill), "OnTrigger");
        }

        [PatchPrefix]
        [HarmonyPriority(Priority.First)]
        public static void Prefix(Skill __instance, ref float val, out float __state)
        {
            // Keep the value from before the boost for Memory's own leveling.
            __state = val;

            if (!HazardousConfig.enabled.Value || val <= 0f || __instance.Id == Memory.id)
                return;

            if (Memory.states.TryGetValue(__instance.SkillManager, out MemoryState state))
                val *= 1f + Math.Min(state.skill.Level, 50) / 50f * HazardousConfig.max_bonus.Value / 100f;
        }

        [PatchPostfix]
        public static void Postfix(Skill __instance, float __state)
        {
            if (!HazardousConfig.enabled.Value || __state <= 0f || !training_skills.Contains(__instance.Id) && !HazardSkill.all.Any(entry => entry.Id == __instance.Id && entry.TrainsMemory))
                return;

            if (Memory.states.TryGetValue(__instance.SkillManager, out MemoryState state))
                state.action.Complete(__state * HazardousConfig.leveling_rate.Value);
        }
    }
}