using System.Runtime.CompilerServices;
using EFT;

namespace HazardousSkills
{
    internal static class Memory
    {
        public const ESkillId id = (ESkillId)11;

        public static readonly ConditionalWeakTable<SkillManager, MemoryState> states = new();
    }
}