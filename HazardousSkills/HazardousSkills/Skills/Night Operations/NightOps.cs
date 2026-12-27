using EFT;
using EFT.InventoryLogic;
using EFT.Trading;
using HarmonyLib;
using HazardousSkills.Debug;
using SPT.Reflection.Patching;
using SPT.Reflection.Utils;
using System.Linq;
using System.Reflection;
using UnityEngine;
using GameSingleton = Comfort.Common.Singleton<EFT.GameWorld>;

namespace HazardousSkills
{
    internal static class Night
    {
        public static bool IsNight()
        {
            if (!GameSingleton.Instantiated) return false;

            GameWorld world = GameSingleton.Instance;
            if (world is HideoutGameWorld || world.MainPlayer == null) return false;
            if (DebugSuite.ForceNight) return true;
            if (world.GameDateTime == null) return false;

            // Labs and Factory don't follow the raid clock.
            string location = world.LocationId?.ToLower();
            if (location == "laboratory" || location == "factory4_day") return false;
            if (location == "factory4_night") return true;

            int hour = world.GameDateTime.Calculate().Hour;
            int start = HazardousConfig.night_start.Value;
            int end = HazardousConfig.night_end.Value;
            return start > end ? hour >= start || hour < end : hour >= start && hour < end;
        }
    }

    internal static class NightOps
    {
        public const ESkillId id = (ESkillId)41;
        private static Player tracked;
        private static Vector3 last_position;
        private static float last_stamina;
        private static float walked;
        public static float raid_strength;

        public static Skill Find(SkillManager manager) => manager == null ? null : ((Skill[])AccessTools.Field(typeof(SkillManager), "Skills").GetValue(manager)).FirstOrDefault(skill => skill.Id == id);

        // Perks grow from 0 to 1 as the skill goes from level 0 to 50.
        public static float Strength(SkillManager manager)
        {
            Skill skill = Find(manager);
            return skill == null || !HazardousConfig.night_ops_enabled.Value ? 0f : Mathf.Clamp01(skill.Level / 50f);
        }

        public static void AddPoints(Player player, float points)
        {
            if (HazardousConfig.night_ops_enabled.Value && NightOpsSkill.states.TryGetValue(player.Skills, out NightOpsState state)) player.ExecuteSkill(() => state.action.Complete(points));
        }

        public static void Update()
        {
            // Remember the level from your last PMC raid, as the menu's copy of your profile may be old.
            Player raider = GameSingleton.Instantiated
                && GameSingleton.Instance is not HideoutGameWorld
                    ? GameSingleton.Instance.MainPlayer
                    : null;
            if (raider != null && raider.Side != EPlayerSide.Savage) raid_strength = Strength(raider.Skills);

            if (!Night.IsNight())
            {
                tracked = null;
                return;
            }

            Player player = GameSingleton.Instance.MainPlayer;
            if (player != tracked)
            {
                tracked = player;
                last_position = player.Position;
                last_stamina = player.Physical.Stamina.Current;
                walked = 0f;
                return;
            }

            Vector3 moved = player.Position - last_position;
            moved.y = 0f;
            last_position = player.Position;

            // Ignore big jumps, such as teleports.
            if (moved.magnitude < 5f) walked += moved.magnitude;
            while (walked >= HazardousConfig.meters_per_point.Value)
            {
                walked -= HazardousConfig.meters_per_point.Value;
                AddPoints(player, 1f);
            }

            // Give back part of the stamina that sprinting just used.
            float current = player.Physical.Stamina.Current;
            if (player.Physical.Sprinting && current < last_stamina)
            {
                current += (last_stamina - current) * HazardousConfig.stamina_saving.Value / 100f * Strength(player.Skills);
                player.Physical.Stamina.Current = current;
            }

            last_stamina = current;
        }
    }

    internal class NightStalkerPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(EnemyInfo), nameof(EnemyInfo.SetVisible));

        [PatchPrefix]
        public static bool Prefix(EnemyInfo __instance, bool __0)
        {
            // Only step in when a bot is about to see you for the first time.
            if (!__0 || __instance.IsVisible || !HazardousConfig.night_stalker.Value || !Night.IsNight()) return true;

            Player player = GameSingleton.Instance.MainPlayer;
            Skill skill = NightOps.Find(player.Skills);
            if (__instance.ProfileId != player.ProfileId || !HazardousConfig.night_ops_enabled.Value || skill == null || skill.Level < 51) return true;

            float limit = __instance.Owner.LookSensor.VisibleDist * (1f - HazardousConfig.stalker_reduction.Value / 100f);
            return Vector3.Distance(__instance.Owner.Position, player.Position) <= limit;
        }
    }

    internal class NightExperiencePatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Skill), nameof(Skill.OnTrigger));

        [PatchPrefix]
        public static void Prefix(Skill __instance, ref float __1)
        {
            if (__1 <= 0f || __instance.Id == NightOps.id || !Night.IsNight()) return;
            __1 *= 1f + HazardousConfig.night_xp_bonus.Value / 100f * NightOps.Strength(__instance.SkillManager);
        }
    }

    internal class NightKillPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(BaseStatisticsManager), nameof(BaseStatisticsManager.OnEnemyKill));

        [PatchPostfix]
        public static void Postfix(BaseStatisticsManager __instance)
        {
            if (__instance.Player != null && __instance.Player.IsYourPlayer && Night.IsNight()) NightOps.AddPoints(__instance.Player, HazardousConfig.night_kill_points.Value);
        }
    }

    internal class NightVisionPricePatch : ModulePatch
    {
        public static float multiplier = 1f;

        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Assortment), nameof(Assortment.GetBarterPrice));

        // Roubles, dollars and euros, so barter trades are left alone.
        public static bool IsMoney(string tpl) => tpl == "5449016a4bdc2d6f028b456f" || tpl == "5696686a4bdc2da3298b456a" || tpl == "569668774bdc2da2298b4568";

        [PatchPostfix]
        public static void Postfix(Assortment __instance, Item[] items, ref Trader.ItemPrice? __result)
        {
            multiplier = 1f;
            if (__result == null || items == null) return;

            float strength = Mathf.Max(NightOps.raid_strength, NightOps.Strength(ClientAppUtils.GetClientApp().Session?.Profile?.Skills));
            float discount = HazardousConfig.night_ops_enabled.Value ? HazardousConfig.price_discount.Value / 100f * strength : 0f;
            if (discount <= 0f) return;

            float total = 0f;
            float saved = 0f;
            foreach (Item item in items)
            {
                BarterScheme scheme = __instance.GetSchemeForItem(item);
                if (scheme == null) continue;

                float cost = (float)scheme[0].Sum(part => part.count);
                total += cost;
                if ((item is NightVision || item is EFT.InventoryLogic.ThermalVision) && IsMoney(scheme[0][0]._tpl)) saved += cost * discount;
            }

            if (total <= 0f || saved <= 0f) return;

            multiplier = 1f - saved / total;
            Trader.ItemPrice price = __result.Value;
            __result = new Trader.ItemPrice(price.CurrencyId, Mathf.CeilToInt(price.Amount * multiplier));
        }
    }

    internal class NightVisionCountPatch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.PropertyGetter(typeof(Requisite), nameof(Requisite.RequiredItemsCount));

        [PatchPostfix]
        public static void Postfix(Requisite __instance, ref int __result)
        {
            if (NightVisionPricePatch.multiplier < 1f && NightVisionPricePatch.IsMoney(__instance.RequiredItem.StringTemplateId)) __result = Mathf.CeilToInt(__result * NightVisionPricePatch.multiplier);
        }
    }
}