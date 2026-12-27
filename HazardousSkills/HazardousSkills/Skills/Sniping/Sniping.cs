using EFT;
using HazardousSkills.Debug;
using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using GameSingleton = Comfort.Common.Singleton<EFT.GameWorld>;

namespace HazardousSkills
{
    internal static class Sniping
    {
        public static readonly ConditionalWeakTable<SkillManager, SnipingState> states = new();

        private static float last_oxygen;
        private static float last_held_time = -10f;
        private static float one_breath_until;
        private static float last_scoped_shot = -100f;
        private static readonly BepInEx.Logging.ManualLogSource log = BepInEx.Logging.Logger.CreateLogSource("Hazardous Sniping");

        public static bool IsScopedAim(Player player)
        {
            Player.FirearmController controller = player.HandsController as Player.FirearmController;

            if (controller == null || !controller.IsAiming)
                return false;

            return !HazardousConfig.scoped_only.Value || player.ProceduralWeaponAnimation.CurrentScope.IsOptic;
        }

        // Runs every frame to stretch held breaths.
        public static void Update()
        {
            if (!HazardousConfig.sniping_enabled.Value || !GameSingleton.Instantiated || GameSingleton.Instance.MainPlayer == null)
                return;

            Player player = GameSingleton.Instance.MainPlayer;
            float oxygen = player.Physical.Oxygen.Current;

            if (player.Physical.HoldingBreath && states.TryGetValue(player.Skills, out SnipingState state))
            {
                last_held_time = Time.time;
                float bonus = Math.Min(state.skill.Level, 50) / 50f * HazardousConfig.breath_bonus.Value / 100f;

                // Give back part of what was just used, so the breath lasts longer.
                if (oxygen < last_oxygen)
                    player.Physical.Oxygen.Current = oxygen + (last_oxygen - oxygen) * (1f - 1f / (1f + bonus));
            }

            last_oxygen = player.Physical.Oxygen.Current;
        }

        public static void OnKill(Player player, float distance, EBodyPart body_part)
        {
            if (!HazardousConfig.sniping_enabled.Value) return;

            if (!states.TryGetValue(player.Skills, out SnipingState state))
            {
                Report("No Sniping XP: the skill wasn't found on your character.");
                return;
            }

            // A target can drop after you lower the scope, so a recent scoped shot counts too.
            float since_shot = Time.time - last_scoped_shot;
            if (!IsScopedAim(player) && since_shot > 10f)
            {
                Report($"No Sniping XP at {distance:0} m: not aiming through a scope, and no scoped shot in the last 10 seconds.");
                return;
            }

            float minimum = HazardousConfig.minimum_distance.Value;
            if (distance >= minimum)
            {
                // One extra helping of XP for every 50 m past the minimum.
                float xp = HazardousConfig.xp_per_kill.Value * (1f + (distance - minimum) / 50f);
                if (body_part == EBodyPart.Head) xp *= 1.5f;

                float before = state.skill.Current;
                player.ExecuteSkill(() => state.action.Complete(xp));
                Report($"Sniping kill at {distance:0} m: {xp:0.00} XP sent, points went from {before:0.00} to {state.skill.Current:0.00}.");
            }
            else Report($"No Sniping XP at {distance:0} m: closer than {minimum:0} m.");

            // The breath may be let go just before the bullet lands.
            bool held = Time.time - last_held_time <= 1.5f;

            if (HazardousConfig.one_breath.Value && state.skill.Level >= 51 && held && distance >= HazardousConfig.one_breath_distance.Value)
            {
                player.Physical.Oxygen.Current = player.Physical.Oxygen.TotalCapacity;
                one_breath_until = Time.time + 5f;
            }
        }

        private static void Report(string text)
        {
            log.LogInfo(text);
            if (DebugSuite.Active) DebugSuite.Log(text);
        }

        public static float RecoilMultiplier(Player player)
        {
            if (!HazardousConfig.sniping_enabled.Value || !IsScopedAim(player) || !states.TryGetValue(player.Skills, out SnipingState state))
                return 1f;

            last_scoped_shot = Time.time;

            // One Breath covers only the next shot.
            if (Time.time < one_breath_until)
            {
                one_breath_until = 0f;
                return 0.1f;
            }

            float level = Math.Min(state.skill.Level, 50) / 50f;
            float multiplier = 1f - level * HazardousConfig.aim_recoil.Value / 100f;

            if (player.IsInPronePose)
                multiplier -= level * HazardousConfig.prone_recoil.Value / 100f;

            return Math.Max(0f, multiplier);
        }
    }
}