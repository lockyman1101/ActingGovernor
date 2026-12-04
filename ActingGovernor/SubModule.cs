using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace ActingGovernor
{
    public sealed class SubModule : MBSubModuleBase
    {
        protected override void OnGameStart(Game game, IGameStarter starter)
        {
            if (game.GameType is Campaign && starter is CampaignGameStarter campaign)
            {
                DailyClanLookup.Install();
                campaign.AddBehavior(new Deputies());
            }
        }
    }

    internal sealed class Deputies : CampaignBehaviorBase
    {
        private const int Wage = 25;
        // Entries are exclusively heroes created below. Never infer ownership from names or skills.
        private List<Hero> agents = new List<Hero>();
        private int paidDay = -1;
        // 0.2 stored seat flags separately. Eligibility now comes from actual
        // occupancy, ownership and travel; old dismissal/loss flags are obsolete.
        private bool unexpectedMembership;
        private bool legacyCampaign;
        private bool warned;

        public override void SyncData(IDataStore store)
        {
            if (store.IsLoading)
            {
                // The old list omits heroes that its hourly loop already removed.
                // Never reconstruct identities from clan, occupation, name or skills.
                List<Hero> oldAgents = null;
                int oldDay = -1;
                legacyCampaign = store.SyncData("acting_governor_created_v1", ref oldAgents)
                    || store.SyncData("acting_governor_paid_day_v1", ref oldDay);
            }
            bool rememberedLegacy = false;
            if (!store.IsLoading) rememberedLegacy = legacyCampaign;
            store.SyncData("ag2_legacy", ref rememberedLegacy);
            legacyCampaign |= rememberedLegacy;
            store.SyncData("ag2_agents", ref agents);
            store.SyncData("ag3_unexpected_membership", ref unexpectedMembership);
            store.SyncData("ag2_paid_day", ref paidDay);
            if (agents == null) agents = new List<Hero>();
        }

        public override void RegisterEvents()
        {
            CampaignEvents.OnGovernorChangedEvent.AddNonSerializedListener(this, GovernorChanged);
            CampaignEvents.OnSettlementOwnerChangedEvent.AddNonSerializedListener(this,
                (site, claim, next, previous, capturer, detail) =>
                {
                    if (!legacyCampaign && site.Town != null && site.OwnerClan != Clan.PlayerClan)
                        foreach (var agent in agents.Where(h => h?.BornSettlement == site).ToArray())
                            Retire(agent, site.Town);
                });
            CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, Reconcile);
            CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, Pay);
        }

        internal bool Owns(Hero hero) => hero != null && agents.Contains(hero);

        private void GovernorChanged(Town town, Hero previous, Hero next)
        {
            if (legacyCampaign || !Owns(previous) || previous.BornSettlement != town.Settlement ||
                previous == next || town.Governor == previous) return;
            if (next == null || town.Governor == next)
                Retire(previous, town);
            // A travelling successor leaves the town slot empty. Keep the former
            // deputy off payroll until the hourly check observes arrival/cancellation.

        }

        private static bool Serving(Hero hero)
        {
            var site = hero?.BornSettlement;
            return site?.Town != null && site.OwnerClan == Clan.PlayerClan &&
                hero.IsActive && site.Town.Governor == hero && hero.GovernorOf == site.Town;
        }

        private void Reconcile()
        {
            if (legacyCampaign)
            {
                if (!warned) TaleWorlds.Library.InformationManager.DisplayMessage(
                    new TaleWorlds.Library.InformationMessage("Acting Governor: legacy save detected. Load a pre-mod backup."));
                warned = true;
                return;
            }
            foreach (var agent in agents.ToArray())
            {
                var site = agent?.BornSettlement;
                if (site?.Town == null) { agents.Remove(agent); continue; }
                if (Serving(agent)) continue;
                if (site.OwnerClan == Clan.PlayerClan && site.Town.Governor == null &&
                    IncomingGovernor(site)) continue;
                Retire(agent, site.Town);
            }
            foreach (var town in Clan.PlayerClan.Fiefs.ToArray())
            {
                var site = town.Settlement;
                if (unexpectedMembership || site.OwnerClan != Clan.PlayerClan || site.IsUnderSiege ||
                    town.Governor != null || agents.Any(h => h.BornSettlement == site) ||
                    IncomingGovernor(site)) continue;
                Appoint(town);
            }
        }

        private void Retire(Hero agent, Town home)
        {
            if (agent == null || !agents.Remove(agent)) return;
            // A subsequent recruitment or different office transfers control to the player.
            if (agent.Clan != null || agent.CompanionOf != null ||
                (agent.GovernorOf != null && agent.GovernorOf != home)) return;
            if (home.Governor == agent && agent.GovernorOf == home)
                ChangeGovernorAction.RemoveGovernorOf(agent);
            agent.HiddenInEncyclopedia = true;
            if (!agent.IsDisabled && agent.IsAlive) DisableHeroAction.Apply(agent);
        }

        private static bool IncomingGovernor(Settlement site)
        {
            var travel = Campaign.Current.GetCampaignBehavior<ITeleportationCampaignBehavior>();
            if (travel == null) return true;
            foreach (var member in Clan.PlayerClan.Heroes)
            {
                travel.GetTargetOfTeleportingHero(member, out var governor, out _, out var target);
                if (governor && target == site) return true;
            }
            return false;
        }

        private void Appoint(Town town)
        {
            var site = town.Settlement;
            var candidates = CharacterObject.All.Where(c => c.IsTemplate &&
                c.Occupation == Occupation.Wanderer).ToList();
            var local = candidates.Where(c => c.Culture == site.Culture).ToList();
            if (local.Count != 0) candidates = local;
            if (candidates.Count == 0) return;
            var template = candidates[MBRandom.RandomInt(candidates.Count)];
            var agent = HeroCreator.CreateSpecialHero(template, site, null, null, 32);
            agents.Add(agent);
            agent.ChangeState(Hero.CharacterStates.Active);
            if (agent.Clan != null || agent.CompanionOf != null ||
                Clan.PlayerClan.Heroes.Contains(agent) || Clan.PlayerClan.Companions.Contains(agent))
            {
                unexpectedMembership = true;
                agents.Remove(agent);
                return;
            }
            agent.HeroDeveloper.SetInitialSkillLevel(DefaultSkills.Steward, MBRandom.RandomInt(75, 101));
            TeleportHeroAction.ApplyImmediateTeleportToSettlement(agent, site);
            ChangeGovernorAction.Apply(town, agent);
        }

        private void Pay()
        {
            int day = (int)Math.Floor(CampaignTime.Now.ToDays);
            if (legacyCampaign || paidDay >= day) return;
            paidDay = day;
            foreach (var agent in agents.Where(Serving))
                GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, agent, Wage, true);
        }
    }
}
