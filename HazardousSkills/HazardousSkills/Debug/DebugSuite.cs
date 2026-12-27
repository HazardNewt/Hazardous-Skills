using BepInEx.Configuration;
using EFT;
using EFT.Animations.NewRecoil;
using EFT.InventoryLogic;
using EFT.Trading;
using HarmonyLib;
using HazardousSkills;
using SPT.Common.Http;
using SPT.Reflection.Patching;
using SPT.Reflection.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using BepInEx;
using System.Globalization;
using GameSingleton = Comfort.Common.Singleton<EFT.GameWorld>;

namespace HazardousSkills.Debug
{
    internal static class DebugSuite
    {
        private static ConfigEntry<bool> enabled;
        private static ConfigEntry<int> font_size;
        private static ConfigEntry<KeyboardShortcut> levels_key;
        private static ConfigEntry<KeyboardShortcut> night_key;
        private static ConfigEntry<KeyboardShortcut> fade_key;
        private static ConfigEntry<KeyboardShortcut> sniper_kill_key;
        private static ConfigEntry<KeyboardShortcut> night_kill_key;
        private static ConfigEntry<KeyboardShortcut> reset_key;

        private static readonly int[] test_points = [0, 2500, 5000, 5100];
        private static int test_index = -1;
        private static bool force_night;

        public static string last_xp = "None yet.";
        public static string last_recoil = "Fire a shot.";
        public static string last_price = "Select an item at a trader.";
        public static string last_kill = "None yet.";
        public static string fade_report = "";
        public static int spots_blocked;
        public static int spots_allowed;
        public static float last_block_distance;

        private static readonly List<string> events = [];
        private static readonly Dictionary<ESkillId, float> points = [];
        private static SkillManager watched;

        private static float hold_start = -1f;
        private static float last_hold;
        private static float sprint_start = -1f;
        private static float sprint_stamina;
        private static string last_sprint = "Sprint for a second or more.";
        private static float one_breath_seen;
        private static int one_breath_count;
        private static GUIStyle style;

        public static bool Active => enabled != null && enabled.Value;
        public static bool ForceNight => Active && force_night;

        public static void Bind(ConfigFile config)
        {
            enabled = config.Bind("Debug", "Debug Suite", false, new ConfigDescription("Shows the test panel and turns on the test keys.", null, new ConfigurationManagerAttributes { Order = 1 }));
            font_size = config.Bind("Debug", "Text size", 14, new ConfigDescription("Size of the panel's text.", new AcceptableValueRange<int>(10, 24)));
            levels_key = config.Bind("Debug", "Cycle all skill levels", new KeyboardShortcut(KeyCode.F5));
            night_key = config.Bind("Debug", "Force night", new KeyboardShortcut(KeyCode.F6));
            fade_key = config.Bind("Debug", "Preview skill fading", new KeyboardShortcut(KeyCode.F7));
            sniper_kill_key = config.Bind("Debug", "Fake a 150 m headshot", new KeyboardShortcut(KeyCode.F8));
            night_kill_key = config.Bind("Debug", "Fake a night kill", new KeyboardShortcut(KeyCode.F9));
            reset_key = config.Bind("Debug", "Reset counters", new KeyboardShortcut(KeyCode.F10));
        }

        public static void Enable()
        {
            new XpBeforeProbe().Enable();
            new XpAfterProbe().Enable();
            new RecoilBeforeProbe().Enable();
            new RecoilAfterProbe().Enable();
            new PriceBeforeProbe().Enable();
            new PriceAfterProbe().Enable();
            new SpotProbe().Enable();
            new KillProbe().Enable();
        }

        private static Player MainPlayer() => GameSingleton.Instantiated && GameSingleton.Instance is not HideoutGameWorld ? GameSingleton.Instance.MainPlayer : null;

        public static SkillManager Manager() => MainPlayer() != null ? MainPlayer().Skills : ClientAppUtils.GetClientApp()?.Session?.Profile?.Skills;

        private static Skill Find(SkillManager manager, int id) => manager == null ? null : ((Skill[])AccessTools.Field(typeof(SkillManager), "Skills").GetValue(manager)).FirstOrDefault(skill => (int)skill.Id == id);

        public static void Log(string text)
        {
            events.Insert(0, $"{Time.time:0.0}s  {text}");
            if (events.Count > 8) events.RemoveAt(events.Count - 1);
        }

        public static void Update()
        {
            if (!Active) return;

            SkillManager manager = Manager();
            Player player = MainPlayer();
            Keys(player);
            WatchPoints(manager);
            if (player != null) WatchBody(player);
        }

        private static bool Pressed(ConfigEntry<KeyboardShortcut> key) => UnityInput.Current.GetKeyDown(key.Value.MainKey) && key.Value.Modifiers.All(UnityInput.Current.GetKey);

        private static void Keys(Player player)
        {
            if (Pressed(levels_key))
            {
                test_index = (test_index + 1) % test_points.Length;
                foreach (HazardSkill definition in HazardSkill.all) DebugCommands.SetSkill(definition.Id.ToString(), test_points[test_index]);
                Log($"Set every Hazardous skill to {test_points[test_index]} points.");
            }

            if (Pressed(night_key))
            {
                force_night = !force_night;
                Log(force_night ? "Night is forced on." : "Night follows the clock.");
            }

            if (Pressed(fade_key)) PreviewFade();
            if (Pressed(reset_key)) Reset();
            if (player == null) return;

            if (Pressed(sniper_kill_key))
            {
                Log("Faked a 150 m headshot. Aim through a scope when you press it.");
                Sniping.OnKill(player, 150f, EBodyPart.Head);
            }

            if (Pressed(night_kill_key) && Night.IsNight())
            {
                Log("Faked a night kill.");
                NightOps.AddPoints(player, HazardousConfig.night_kill_points.Value);
            }
        }

        // Logs every change to a Hazardous skill's points, whatever caused it.
        private static void WatchPoints(SkillManager manager)
        {
            if (manager != watched)
            {
                watched = manager;
                points.Clear();
            }

            foreach (HazardSkill definition in HazardSkill.all)
            {
                Skill skill = Find(manager, (int)definition.Id);
                if (skill == null) continue;

                if (points.TryGetValue(definition.Id, out float before) && Mathf.Abs(skill.Current - before) > 0.001f) Log($"{definition.Id} {skill.Current - before:+0.00;-0.00} points.");
                points[definition.Id] = skill.Current;
            }
        }

        private static void WatchBody(Player player)
        {
            if (player.Physical.HoldingBreath && hold_start < 0f) hold_start = Time.time;
            if (!player.Physical.HoldingBreath && hold_start >= 0f)
            {
                last_hold = Time.time - hold_start;
                hold_start = -1f;
            }

            if (player.Physical.Sprinting && sprint_start < 0f)
            {
                sprint_start = Time.time;
                sprint_stamina = player.Physical.Stamina.Current;
            }

            if (!player.Physical.Sprinting && sprint_start >= 0f)
            {
                float seconds = Time.time - sprint_start;
                if (seconds >= 1f) last_sprint = $"{(sprint_stamina - player.Physical.Stamina.Current) / seconds:0.00} stamina per second over {seconds:0.0}s";
                sprint_start = -1f;
            }

            float until = (float)AccessTools.Field(typeof(Sniping), "one_breath_until").GetValue(null);
            if (until > one_breath_seen)
            {
                one_breath_seen = until;
                one_breath_count++;
                Log("One Breath triggered.");
            }
        }

        private static void Reset()
        {
            events.Clear();
            spots_blocked = 0;
            spots_allowed = 0;
            one_breath_count = 0;
            last_hold = 0f;
            last_xp = "None yet.";
            last_recoil = "Fire a shot.";
            last_price = "Select an item at a trader.";
            last_kill = "None yet.";
            last_sprint = "Sprint for a second or more.";
            fade_report = "";
        }

        private static async void PreviewFade()
        {
            try
            {
                string body = "{}";
                Player player = MainPlayer();

                // The server only updates your profile after a raid, so send it what your PMC has right now.
                if (player != null && player.Side != EPlayerSide.Savage)
                {
                    Skill[] skills = (Skill[])AccessTools.Field(typeof(SkillManager), "Skills").GetValue(player.Skills);
                    string values = string.Join(",", skills.Select(skill => $"\"{skill.Id}\":{skill.Current.ToString(CultureInfo.InvariantCulture)}"));
                    body = "{\"skills\":{" + values + "}}";
                }

                fade_report = await RequestHandler.PostJsonAsync("/hazardousskills/fadepreview", body);
            }
            catch (Exception exception)
            {
                fade_report = $"Couldn't reach the server: {exception.Message}";
            }
        }

        private static string Title(string text) => $"\n<b><color=#ffd27f>{text}</color></b>";

        private static string State(bool on) => on ? "<color=#7fff7f>ON</color>" : "<color=#ff7f7f>OFF</color>";

        private static string Header(SkillManager manager, int id, string name, bool on)
        {
            Skill skill = Find(manager, id);
            return Title(name) + (skill == null ? "  missing" : $"  level {skill.Level}, {skill.Current:0.00} points  {State(on)}");
        }

        private static float Scale(SkillManager manager, int id)
        {
            Skill skill = Find(manager, id);
            return skill == null ? 0f : Math.Min(skill.Level, 50) / 50f;
        }

        private static bool Elite(SkillManager manager, int id) => Find(manager, id)?.Level >= 51;

        public static void Draw()
        {
            if (!Active) return;

            style ??= new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            style.fontSize = font_size.Value;
            style.normal.textColor = Color.white;

            SkillManager manager = Manager();
            Player player = MainPlayer();
            List<string> lines = [];
            lines.Add($"<b>HAZARDOUS SKILLS DEBUG</b>\n{levels_key.Value} levels, {night_key.Value} night, {fade_key.Value} fade, {sniper_kill_key.Value} headshot, {night_kill_key.Value} night kill, {reset_key.Value} reset");

            float memory = Scale(manager, 11);
            lines.Add(Header(manager, 11, "MEMORY", HazardousConfig.enabled.Value));
            lines.Add($"XP bonus should be +{memory * HazardousConfig.max_bonus.Value:0.0}%");
            lines.Add($"Fade reduction should be {memory * HazardousConfig.max_reduction.Value:0.0}%");
            lines.Add($"Never forgets: {State(Elite(manager, 11) && HazardousConfig.elite_never_forgets.Value)}");
            lines.Add($"Last skill gain: {last_xp}");
            if (fade_report != "") lines.Add(fade_report);

            float sniping = Scale(manager, 31);
            lines.Add(Header(manager, 31, "SNIPING", HazardousConfig.sniping_enabled.Value));
            lines.Add($"Recoil should be -{sniping * HazardousConfig.aim_recoil.Value:0.0}% aiming, -{sniping * (HazardousConfig.aim_recoil.Value + HazardousConfig.prone_recoil.Value):0.0}% prone");
            lines.Add($"Last shot: {last_recoil}");
            lines.Add($"Breath should last {sniping * HazardousConfig.breath_bonus.Value:0.0}% longer");
            lines.Add($"Breath held: {(hold_start >= 0f ? Time.time - hold_start : last_hold):0.00}s");
            float armed = player == null ? 0f : (float)AccessTools.Field(typeof(Sniping), "one_breath_until").GetValue(null) - Time.time;
            lines.Add($"One Breath: {State(Elite(manager, 31) && HazardousConfig.one_breath.Value)}, triggered {one_breath_count}{(armed > 0f ? $", armed for {armed:0.0}s" : "")}");
            if (player != null) lines.Add($"Scoped aim: {State(Sniping.IsScopedAim(player))}, prone: {State(player.IsInPronePose)}");

            float night = NightOps.Strength(manager);
            lines.Add(Header(manager, 41, "NIGHT OPERATIONS", HazardousConfig.night_ops_enabled.Value));
            if (player != null) lines.Add($"Night: {State(Night.IsNight())}{(force_night ? " (forced)" : "")}, {GameSingleton.Instance.LocationId}, hour {GameSingleton.Instance.GameDateTime?.Calculate().Hour}");
            lines.Add($"Sprint stamina saved should be {night * HazardousConfig.stamina_saving.Value:0.0}%");
            lines.Add($"Last sprint: {last_sprint}");
            lines.Add($"Night XP bonus should be +{night * HazardousConfig.night_xp_bonus.Value:0.0}%");
            lines.Add($"Night vision discount should be {night * HazardousConfig.price_discount.Value:0.0}%");
            lines.Add($"Last price: {last_price}");
            lines.Add($"Night Stalker: {State(Elite(manager, 41) && HazardousConfig.night_stalker.Value)}, spots blocked {spots_blocked}, allowed {spots_allowed}, last blocked at {last_block_distance:0} m");
            float walked = (float)AccessTools.Field(typeof(NightOps), "walked").GetValue(null);
            lines.Add($"Next walking point: {walked:0.0} of {HazardousConfig.meters_per_point.Value} m");

            lines.Add(Title("KILLS AND EVENTS"));
            lines.Add($"Last kill: {last_kill}");
            lines.AddRange(events);

            string text = string.Join("\n", lines);
            float width = font_size.Value * 34f;
            float height = style.CalcHeight(new GUIContent(text), width);
            GUI.Box(new Rect(10f, 10f, width + 16f, height + 16f), GUIContent.none);
            GUI.Label(new Rect(18f, 18f, width, height), text, style);
        }
    }

    // The probes run before and after the mod's own patches, so they show the real change.
    internal class XpBeforeProbe : ModulePatch
    {
        public static float value;

        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Skill), nameof(Skill.OnTrigger));

        [PatchPrefix]
        [HarmonyPriority(900)]
        public static void Prefix(float __1) => value = __1;
    }

    internal class XpAfterProbe : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Skill), nameof(Skill.OnTrigger));

        [PatchPrefix]
        [HarmonyPriority(-100)]
        public static void Prefix(Skill __instance, float __1)
        {
            if (!DebugSuite.Active || XpBeforeProbe.value <= 0f || __instance.Id == (ESkillId)11 || __instance.SkillManager != DebugSuite.Manager()) return;
            DebugSuite.last_xp = $"{__instance.Id} {XpBeforeProbe.value:0.000} became {__1:0.000} ({__1 / XpBeforeProbe.value - 1f:+0.0%;-0.0%;0.0%})";
        }
    }

    internal class RecoilBeforeProbe : ModulePatch
    {
        public static float value;

        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(NewRecoilShotEffect), "AddRecoilForce");

        [PatchPrefix]
        [HarmonyPriority(900)]
        public static void Prefix(float __0) => value = __0;
    }

    internal class RecoilAfterProbe : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(NewRecoilShotEffect), "AddRecoilForce");

        [PatchPrefix]
        [HarmonyPriority(-100)]
        public static void Prefix(NewRecoilShotEffect __instance, float __0)
        {
            if (!DebugSuite.Active || !GameSingleton.Instantiated || RecoilBeforeProbe.value == 0f) return;

            object controller = AccessTools.Field(typeof(NewRecoilShotEffect), "_firearmController").GetValue(__instance);
            if (!ReferenceEquals(controller, GameSingleton.Instance.MainPlayer?.HandsController)) return;
            DebugSuite.last_recoil = $"force {RecoilBeforeProbe.value:0.00} became {__0:0.00} ({__0 / RecoilBeforeProbe.value - 1f:+0.0%;-0.0%;0.0%})";
        }
    }

    internal class PriceBeforeProbe : ModulePatch
    {
        public static int value;

        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Assortment), nameof(Assortment.GetBarterPrice));

        [PatchPostfix]
        [HarmonyPriority(900)]
        public static void Postfix(Trader.ItemPrice? __result) => value = __result?.Amount ?? 0;
    }

    internal class PriceAfterProbe : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Assortment), nameof(Assortment.GetBarterPrice));

        [PatchPostfix]
        [HarmonyPriority(-100)]
        public static void Postfix(Item[] items, Trader.ItemPrice? __result)
        {
            if (!DebugSuite.Active || __result == null || items == null || items.Length == 0) return;
            DebugSuite.last_price = $"{items[0].StringTemplateId}: {PriceBeforeProbe.value} became {__result.Value.Amount}";
        }
    }

    internal class SpotProbe : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(EnemyInfo), nameof(EnemyInfo.SetVisible));

        [PatchPostfix]
        public static void Postfix(EnemyInfo __instance, bool __0, bool __runOriginal)
        {
            if (!DebugSuite.Active || !__0 || !GameSingleton.Instantiated) return;

            Player player = GameSingleton.Instance.MainPlayer;
            if (player == null || __instance.ProfileId != player.ProfileId) return;

            if (__runOriginal)
            {
                DebugSuite.spots_allowed++;
                return;
            }

            DebugSuite.spots_blocked++;
            DebugSuite.last_block_distance = Vector3.Distance(__instance.Owner.Position, player.Position);
        }
    }

    internal class KillProbe : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(BaseStatisticsManager), nameof(BaseStatisticsManager.OnEnemyKill));

        [PatchPostfix]
        public static void Postfix(BaseStatisticsManager __instance, float distance, EBodyPart bodyPart)
        {
            if (!DebugSuite.Active || __instance.Player == null || !__instance.Player.IsYourPlayer) return;
            DebugSuite.last_kill = $"{distance:0} m, {bodyPart}";
            DebugSuite.Log($"Kill at {distance:0} m, {bodyPart}.");
        }
    }
}