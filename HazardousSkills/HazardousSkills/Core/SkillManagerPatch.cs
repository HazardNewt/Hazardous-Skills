using System;
using System.Linq;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal class SkillManagerPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Constructor(typeof(SkillManager), Type.EmptyTypes);
        }

        [PatchPostfix]
        public static void Postfix(SkillManager __instance, ref Skill[] ___Skills, ref Skill[] ___DisplayList)
        {
            foreach (HazardSkill definition in HazardSkill.all)
            {
                Skill created = definition.Create(__instance);
                AccessTools.Field(typeof(Skill), "Locked").SetValue(created, false);

                ___Skills = ___Skills.Where(skill => skill.Id != created.Id).Append(created).ToArray();
                ___DisplayList = ___DisplayList.Where(skill => skill.Id != created.Id).Append(created).ToArray();
            }
        }
    }
}