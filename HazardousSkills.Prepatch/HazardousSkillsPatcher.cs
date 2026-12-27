using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;

namespace HazardousSkills
{
    public static class HazardousSkillsPatcher
    {
        public static IEnumerable<string> TargetDLLs { get; } = new[] { "Assembly-CSharp.dll" };

        public static void Patch(AssemblyDefinition assembly)
        {
            AddValue(assembly, "EFT.ESkillId", "Memory", 11);
            AddValue(assembly, "EFT.EBuffId", "HazardMemoryLearning", 1100);
            AddValue(assembly, "EFT.EBuffId", "HazardMemoryFading", 1101);
            AddValue(assembly, "EFT.EBuffId", "HazardMemoryElite", 1102);

            AddValue(assembly, "EFT.ESkillId", "Sniping", 31);
            AddValue(assembly, "EFT.EBuffId", "HazardSnipingAim", 1103);
            AddValue(assembly, "EFT.EBuffId", "HazardSnipingProne", 1104);
            AddValue(assembly, "EFT.EBuffId", "HazardSnipingBreath", 1105);
            AddValue(assembly, "EFT.EBuffId", "HazardSnipingOneBreath", 1106);

            AddValue(assembly, "EFT.ESkillId", "NightOps", 41);
            AddValue(assembly, "EFT.EBuffId", "HazardNightStamina", 1107);
            AddValue(assembly, "EFT.EBuffId", "HazardNightLearning", 1108);
            AddValue(assembly, "EFT.EBuffId", "HazardNightTrade", 1109);
            AddValue(assembly, "EFT.EBuffId", "HazardNightStalker", 1110);
        }

        private static void AddValue(AssemblyDefinition assembly, string enum_name, string name, int value)
        {
            TypeDefinition type = assembly.MainModule.GetType(enum_name);

            // Leave the enum alone if the name is already there.
            if (type.Fields.Any(field => field.Name == name))
                return;

            // Stop if something else is already using the number.
            if (type.Fields.Any(field => field.HasConstant && Convert.ToInt32(field.Constant) == value))
                throw new InvalidOperationException($"{enum_name} number {value} is already taken.");

            FieldDefinition entry = new FieldDefinition(name, FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault, type);
            entry.Constant = value;

            // The constant has to match the enum's underlying type.
            if (type.Fields.First(field => field.Name == "value__").FieldType.MetadataType == MetadataType.Byte)
                entry.Constant = (byte)value;

            TypeDefinition attribute_type = assembly.MainModule.GetType("EFT.JsonEnumNameAttribute");
            CustomAttribute attribute = new CustomAttribute(attribute_type.Methods.First(method => method.IsConstructor && method.Parameters.Count == 1));
            attribute.ConstructorArguments.Add(new CustomAttributeArgument(assembly.MainModule.TypeSystem.String, name));
            entry.CustomAttributes.Add(attribute);
            type.Fields.Add(entry);
        }
    }
}