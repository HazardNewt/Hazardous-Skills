using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.UI;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;
using UnityEngine.UI;

namespace HazardousSkills
{
    internal class SkillIconPatch : ModulePatch
    {
        private static readonly Dictionary<string, Sprite> sprites = [];

        protected override MethodBase GetTargetMethod()
        {
            return AccessTools.Method(typeof(SkillIcon), nameof(SkillIcon.Show));
        }

        [PatchPostfix]
        [HarmonyPriority(Priority.Low)]
        public static void Postfix(SkillIcon __instance, Skill skill, Image ____icon)
        {
            HazardSkill definition = HazardSkill.all.FirstOrDefault(entry => entry.Id == skill.Id);

            if (definition == null)
                return;

            __instance.gameObject.SetActive(definition.IsEnabled);

            Sprite sprite = LoadSprite(definition.Icon);

            if (sprite != null)
                ____icon.sprite = sprite;
        }

        internal static Sprite LoadSprite(string file)
        {
            if (sprites.TryGetValue(file, out Sprite loaded) && loaded != null)
                return loaded;

            string folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string path = Path.Combine(folder, "icons", file);

            if (!File.Exists(path))
                return null;

            Texture2D texture = new(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            sprites[file] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            return sprites[file];
        }
    }
}