using System;
using System.Linq;
using BepInEx.Configuration;
using EFT;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    internal abstract class HazardSkill
    {
        public static readonly HazardSkill[] all = [new MemorySkill(), new SnipingSkill(), new NightOpsSkill()];

        public static HazardSkill FindByBuff(SkillManager.Buff buff) => buff == null ? null : all.FirstOrDefault(skill => skill.BuffIds.Contains((int)buff.Id));

        public abstract ESkillId Id { get; }
        public abstract ESkillClass Class { get; }
        public abstract string Icon { get; }

        public virtual bool IsEnabled => true;
        public virtual int[] BuffIds => [];
        public virtual bool TrainsMemory => false;
        public virtual ModulePatch[] Patches => [];

        // Return false to hide a perk from the skills menu.
        public virtual bool ShowsBuff(int buff_id) => true;
        public virtual void Bind(ConfigFile config) { }
        public virtual void Update() { }

        public virtual Skill Create(SkillManager manager) => new(manager, Id, Class, [], []);
    }
}