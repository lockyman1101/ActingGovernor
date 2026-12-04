using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;

namespace ActingGovernor
{
    // Only the two daily behavior methods in 1.5.7 use this substitute lookup.
    // Hero.Clan itself and both governor appointment interfaces remain native.
    internal static class DailyClanLookup
    {
        private static bool installed;
        internal static void Install()
        {
            if (installed) return;
            var harmony = new Harmony("ActingGovernor.DailyClanLookup");
            var patch = new HarmonyMethod(typeof(DailyClanLookup), nameof(Rewrite));
            foreach (var type in new[] { typeof(GovernorCampaignBehavior), typeof(BuildingsCampaignBehavior) })
                harmony.Patch(AccessTools.DeclaredMethod(type, "DailyTickSettlement"), transpiler: patch);
            installed = true;
        }

        private static IEnumerable<CodeInstruction> Rewrite(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var clan = AccessTools.PropertyGetter(typeof(Hero), nameof(Hero.Clan));
            var leader = AccessTools.PropertyGetter(typeof(Clan), nameof(Clan.Leader));
            for (int i = 0; i + 1 < code.Count; i++)
            {
                if (!code[i].Calls(clan) || !code[i + 1].Calls(leader)) continue;
                code[i].opcode = OpCodes.Call;
                code[i].operand = AccessTools.Method(typeof(DailyClanLookup), nameof(ForDailyEffect));
            }
            return code;
        }

        private static Clan ForDailyEffect(Hero hero)
        {
            var clan = hero.Clan;
            if (clan != null) return clan;
            var behavior = Campaign.Current?.GetCampaignBehavior<Deputies>();
            return behavior?.Owns(hero) == true ? hero.BornSettlement.OwnerClan : null;
        }
    }
}
