using BepInEx;
using HazardousSkills.Debug;
using SPT.Reflection.Patching;

namespace HazardousSkills
{
    [BepInPlugin("com.hazardnewt.hazardousskills", "Hazardous Skills", "1.0.0")]
    public class HazardousSkillsPlugin : BaseUnityPlugin
    {
        private void Awake()
        {
            foreach (HazardSkill skill in HazardSkill.all) skill.Bind(Config);
            DebugSuite.Bind(Config);
            DebugSuite.Enable();
            DebugCommands.Register();
            new SkillManagerPatch().Enable();
            new SkillIconPatch().Enable();
            new SkillPanelPatch().Enable();
            new BuffIconPatch().Enable();
            new BuffPanelPatch().Enable();

            foreach (HazardSkill skill in HazardSkill.all)
            {
                foreach (ModulePatch patch in skill.Patches) patch.Enable();
            }
        }

        private void Update()
        {
            foreach (HazardSkill skill in HazardSkill.all) skill.Update();
            DebugSuite.Update();
        }

        private void OnGUI()
        {
            DebugSuite.Draw();
        }
    }
}