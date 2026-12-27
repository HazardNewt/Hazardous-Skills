using System;
using BepInEx.Configuration;
using EFT;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal class SnipingSkill : HazardSkill
    {
        public override ESkillId Id => (ESkillId)31;
        public override ESkillClass Class => ESkillClass.Combat;
        public override string Icon => "SnipingSkill.png";

        public override bool IsEnabled => HazardousConfig.sniping_enabled.Value;
        public override int[] BuffIds => [1103, 1104, 1105, 1106];
        public override ModulePatch[] Patches => [new SnipingKillPatch(), new SnipingRecoilPatch(), new SnipingFatiguePatch()];

        public override void Bind(ConfigFile config) => HazardousConfig.BindSniping(config);
        public override void Update() => Sniping.Update();
        public override bool ShowsBuff(int buff_id) => HazardousConfig.sniping_enabled.Value && (buff_id != 1106 || HazardousConfig.one_breath.Value);

        public override Skill Create(SkillManager manager)
        {
            SkillManager.Buff[] buffs =
            [
                new SkillManager.FloatBuff { Id = (EBuffId)1103 }.Custom(level => Math.Min(level, 50) / 50f * HazardousConfig.aim_recoil.Value / 100f),
                new SkillManager.FloatBuff { Id = (EBuffId)1104 }.Custom(level => Math.Min(level, 50) / 50f * HazardousConfig.prone_recoil.Value / 100f),
                new SkillManager.FloatBuff { Id = (EBuffId)1105 }.Custom(level => Math.Min(level, 50) / 50f * HazardousConfig.breath_bonus.Value / 100f),
                new SkillManager.BooleanBuff { Id = (EBuffId)1106, BuffType = SkillManager.EBuffType.Elite }
            ];

            SkillManager.SkillAction action = new SkillManager.SkillAction();
            Skill sniping = new Skill(manager, Id, Class, new[] { action.Factor(1f) }, buffs);
            Sniping.states.Add(manager, new SnipingState { skill = sniping, action = action });
            return sniping;
        }
    }
}