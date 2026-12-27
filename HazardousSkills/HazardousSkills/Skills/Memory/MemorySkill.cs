using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EFT;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal class MemorySkill : HazardSkill
    {
        public override ESkillId Id => Memory.id;
        public override ESkillClass Class => ESkillClass.Mental;
        public override string Icon => "MemorySkill.png";

        public override bool IsEnabled => HazardousConfig.enabled.Value;
        public override int[] BuffIds => [1100, 1101, 1102];
        public override ModulePatch[] Patches => [new SkillGainPatch()];

        public override void Bind(ConfigFile config) => HazardousConfig.BindMemory(config);

        public override bool ShowsBuff(int buff_id)
        {
            if (!HazardousConfig.enabled.Value)
                return false;

            if (buff_id == 1101)
                return HazardousConfig.fading_enabled.Value;

            if (buff_id == 1102)
                return HazardousConfig.fading_enabled.Value && HazardousConfig.elite_never_forgets.Value;

            return true;
        }

        public override Skill Create(SkillManager manager)
        {
            List<SkillManager.Buff> buffs = [];
            buffs.Add(new SkillManager.FloatBuff { Id = (EBuffId)1100 }.Custom(level => HazardousConfig.enabled.Value ? Math.Min(level, 50) / 50f * HazardousConfig.max_bonus.Value / 100f : 0f));
            buffs.Add(new SkillManager.FloatBuff { Id = (EBuffId)1101 }.Custom(level => HazardousConfig.enabled.Value && HazardousConfig.fading_enabled.Value ? Math.Min(level, 50) / 50f * HazardousConfig.max_reduction.Value / 100f : 0f));
            buffs.Add(new SkillManager.BooleanBuff { Id = (EBuffId)1102, BuffType = SkillManager.EBuffType.Elite });

            SkillManager.SkillAction action = new();
            Skill memory = new(manager, Id, Class, new[] { action.Factor(1f) }, buffs.ToArray());
            Memory.states.Add(manager, new MemoryState { skill = memory, action = action });
            return memory;
        }
    }
}