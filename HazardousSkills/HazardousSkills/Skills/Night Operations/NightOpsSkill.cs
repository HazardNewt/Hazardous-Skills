using System;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using EFT;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal class NightOpsSkill : HazardSkill
    {
        public static readonly ConditionalWeakTable<SkillManager, NightOpsState> states = new();

        public override ESkillId Id => (ESkillId)41;
        public override ESkillClass Class => ESkillClass.Practical;
        public override string Icon => "NightOperationsSkill.png";

        public override bool IsEnabled => HazardousConfig.night_ops_enabled.Value;
        public override int[] BuffIds => [1107, 1108, 1109, 1110];
        public override bool TrainsMemory => true;
        public override ModulePatch[] Patches => [new NightStalkerPatch(), new NightExperiencePatch(), new NightKillPatch(), new NightVisionPricePatch(), new NightVisionCountPatch()];

        public override void Bind(ConfigFile config) => HazardousConfig.BindNightOps(config);
        public override void Update() => NightOps.Update();
        public override bool ShowsBuff(int buff_id) => HazardousConfig.night_ops_enabled.Value && (buff_id != 1110 || HazardousConfig.night_stalker.Value);

        public override Skill Create(SkillManager manager)
        {
            SkillManager.Buff[] buffs =
            [
                new SkillManager.FloatBuff { Id = (EBuffId)1107 }.Custom(level => Math.Min(level, 50) / 50f * HazardousConfig.stamina_saving.Value / 100f),
                new SkillManager.FloatBuff { Id = (EBuffId)1108 }.Custom(level => Math.Min(level, 50) / 50f * HazardousConfig.night_xp_bonus.Value / 100f),
                new SkillManager.FloatBuff { Id = (EBuffId)1109 }.Custom(level => Math.Min(level, 50) / 50f * HazardousConfig.price_discount.Value / 100f),
                new SkillManager.BooleanBuff { Id = (EBuffId)1110, BuffType = SkillManager.EBuffType.Elite }
            ];

            SkillManager.SkillAction action = new SkillManager.SkillAction();
            Skill night_ops = new Skill(manager, Id, Class, new[] { action.Factor(1f) }, buffs);
            states.Add(manager, new NightOpsState { action = action });
            return night_ops;
        }
    }
}