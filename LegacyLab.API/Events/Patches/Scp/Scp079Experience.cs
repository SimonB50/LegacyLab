#if SERVER_GE_8
using System;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Scp;

#if SERVER_GE_9
using Mirror;
#else
using UnityEngine.Networking;
#endif

#if SERVER_GE_12
using UnityEngine;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Scp;

internal static class Scp079ExperienceEvents
{
    /// <summary>
    /// Raises GainingExperience and, when the (possibly changed) amount levels SCP-079 up, GainingLevel.
    /// </summary>
    /// <param name="player">The SCP-079 player.</param>
    /// <param name="amount">The amount to grant; changed by the handlers or capped when the level up is cancelled.</param>
    /// <param name="currentLevel">The current level index (0 = first tier).</param>
    /// <param name="levelFor">Returns the level index reached with the given amount.</param>
    /// <param name="maxAmountForLevel">Returns the largest amount that keeps the current level.</param>
    /// <returns>Whether any experience may be granted.</returns>
    internal static bool Raise(PlayerWrapper player, ref float amount, int currentLevel, Func<float, int> levelFor, Func<float> maxAmountForLevel)
    {
        var ev = new Scp079GainingExperienceEventArgs(player, amount);
        ScpEvents.OnScp079GainingExperience(ev);
        if (!ev.IsAllowed)
            return false;

        amount = ev.Amount;
        if (amount <= 0f)
            return true;

        int newLevel = levelFor(amount);
        if (newLevel <= currentLevel)
            return true;

        var levelEv = new Scp079GainingLevelEventArgs(player, currentLevel + 1, newLevel + 1);
        ScpEvents.OnScp079GainingLevel(levelEv);
        if (levelEv.IsAllowed)
            return true;

        amount = Math.Min(amount, maxAmountForLevel());
        return amount > 0f;
    }
}

#if SERVER_LE_11
// v8-v11: Scp079PlayerScript.AddExperience adds the amount and OnExpChange levels up while the experience reaches the
// next level's unlockExp (subtracting it each time).
[HarmonyPatch(typeof(Scp079PlayerScript), nameof(Scp079PlayerScript.AddExperience))]
public static class Scp079GainingExperiencePatch
{
    public static bool Prefix(Scp079PlayerScript __instance, ref float amount)
    {
        if (__instance == null || !NetworkServer.active)
            return true;

        PlayerWrapper player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
            return true;

        Scp079PlayerScript.Level079[] levels = __instance.levels;
        int current = __instance.Lvl;
        float exp = __instance.Exp;

        return Scp079ExperienceEvents.Raise(
            player,
            ref amount,
            current,
            gained =>
            {
                int level = current;
                float left = exp + gained;
                while (level < levels.Length - 1 && left >= levels[level + 1].unlockExp)
                {
                    level++;
                    left -= levels[level].unlockExp;
                }

                return level;
            },
            () => levels[current + 1].unlockExp - exp - 0.01f);
    }
}
#else
// v12+: Scp079TierManager.ServerGrantExperience adds whole points to TotalExp; the tier is the number of absolute
// thresholds reached.
[HarmonyPatch(typeof(global::PlayerRoles.PlayableScps.Scp079.Scp079TierManager), nameof(global::PlayerRoles.PlayableScps.Scp079.Scp079TierManager.ServerGrantExperience))]
public static class Scp079GainingExperiencePatch
{
    public static bool Prefix(global::PlayerRoles.PlayableScps.Scp079.Scp079TierManager __instance, ref int amount)
    {
        if (__instance == null || amount <= 0 || !NetworkServer.active || !__instance.Role.TryGetOwner(out ReferenceHub owner))
            return true;

        PlayerWrapper player = PlayerWrapper.Get(owner);
        if (player == null)
            return true;

        int[] thresholds = __instance.AbsoluteThresholds;
        int count = __instance._thresholdsCount;
        int current = __instance.AccessTierIndex;
        int total = __instance.TotalExp;

        float value = amount;
        bool allowed = Scp079ExperienceEvents.Raise(
            player,
            ref value,
            current,
            gained =>
            {
                int level = 0;
                int reached = total + Mathf.RoundToInt(gained);
                while (level < count && reached >= thresholds[level])
                    level++;

                return level;
            },
            () => thresholds[current] - 1 - total);

        amount = Mathf.RoundToInt(value);
        return allowed;
    }
}
#endif
#endif
