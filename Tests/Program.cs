using ActingGovernor;
using TaleWorlds.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Actions;
using System.Reflection;

var clan = Clan.PlayerClan;
var formal = new Hero { Clan = clan };
clan.Leader = formal;
Town Site()
{
    var town = new Town();
    town.Settlement.Town = town;
    town.Settlement.OwnerClan = clan;
    Town.AllFiefs.Add(town);
    clan.Fiefs.Add(town);
    return town;
}
void Check(bool ok,string name)
{
    if (!ok) throw new Exception(name);
    Console.WriteLine("PASS " + name);
}
CampaignBehaviorBase Start()
{
    CampaignEvents.Reset();
    var starter = new CampaignGameStarter();
    typeof(SubModule).GetMethod("OnGameStart", BindingFlags.NonPublic | BindingFlags.Instance)
        .Invoke(new SubModule(), new object[] { new Game(), starter });
    starter.Behavior.RegisterEvents();
    return starter.Behavior;
}
var behavior = Start();
void Reload()
{
    var save = new Store();
    behavior.SyncData(save);
    behavior = Start();
    save.IsLoading = true;
    behavior.SyncData(save);
}
void Hour() => CampaignEvents.HourlyTickEvent.Fire();
void Day() => CampaignEvents.DailyTickEvent.Fire();
var a = Site(); var b = Site(); var other = Site();
other.Governor = formal;
Hour();
var dismissed = a.Governor; var waiting = b.Governor;
Check(dismissed != null && waiting != null && Hero.Created == 2 && other.Governor == formal,
      "one deputy per vacancy; existing governor preserved");
Check(clan.Heroes.SequenceEqual(new[]{formal}) && clan.Companions.Count == 0 && dismissed.Clan == null,
      "factory and real membership setter model leave both rosters untouched");
Check(new GovernorCampaignBehavior().DailyTickSettlement(a) == formal &&
      new BuildingsCampaignBehavior().DailyTickSettlement(b) == formal && dismissed.Clan == null,
      "real Harmony rewrites native-shaped daily lookups without assigning a clan");
Day(); Reload(); Day();
Check(GiveGoldAction.Paid == 50 && a.Governor == dismissed, "same-day reload does not charge twice");
for (int cycle = 0; cycle < 25; cycle++)
{
    var old = a.Governor;
    int before = Hero.Created;
    ChangeGovernorAction.RemoveGovernorOf(old);
    CheckRetired(old);
    if (a.Governor != null || Hero.Created != before) throw new Exception("spawn during dismissal");
    Reload(); Day(); Hour(); Hour();
    if (GiveGoldAction.Paid != 50 || Hero.Created != before + 1 || a.Governor == old ||
        HeroCreator.All.Count(h => h.IsActive && h.BornSettlement == a.Settlement) != 1)
        throw new Exception("duplicate appointment or same-day pay");
}
void CheckRetired(Hero old)
{
    if (old.IsActive || !old.IsDisabled || !old.HiddenInEncyclopedia || old.CurrentSettlement != null ||
        old.GovernorOf != null || clan.Heroes.Contains(old) || clan.Companions.Contains(old))
        throw new Exception("retired deputy still visible or in office");
}
Check(HeroCreator.All.Count(h => !h.HiddenInEncyclopedia)==2, "25 dismissal/reload/refill cycles retain exactly two visible deputies across two fiefs");
CampaignTime.Now.ToDays++; Day(); Reload(); Day();
Check(GiveGoldAction.Paid==100, "only two serving deputies earn the next day's pay once");
ChangeGovernorAction.Apply(b,formal);
Reload(); Hour(); CampaignTime.Now.ToDays++; Day();
Check(waiting.IsActive && b.Governor == null && GiveGoldAction.Paid == 125, "in-transit governor blocks replacement and former deputy pay");
formal.CurrentSettlement = b.Settlement; ChangeGovernorAction.Apply(b,formal); Hour();
CheckRetired(waiting);
Check(b.Governor==formal && formal.IsActive && !formal.HiddenInEncyclopedia, "formal successor protected");
var lost=a.Governor; int prior=Hero.Created;
a.Settlement.OwnerClan = new Clan(); clan.Fiefs.Remove(a);
CampaignEvents.OnSettlementOwnerChangedEvent.Fire(a.Settlement,formal);
CheckRetired(lost); CampaignTime.Now.ToDays++; Day(); Hour(); Reload(); Hour();
Check(a.Governor==null && Hero.Created==prior && GiveGoldAction.Paid==125,"loss immediately retires and stops pay even before hourly check");
a.Settlement.OwnerClan=clan; clan.Fiefs.Add(a); Hour(); Hour(); Reload(); Hour();
Check(a.Governor!=null && a.Governor!=lost && Hero.Created==prior+1,"regrant refills once");
var oldVacancy=Site(); var save02=new Store(); behavior.SyncData(save02);
var oldSeats=new Dictionary<string,int>{{oldVacancy.Settlement.StringId,2}};
save02.SyncData("ag2_seats", ref oldSeats); save02.IsLoading=true; behavior=Start(); behavior.SyncData(save02);
oldVacancy.Settlement.IsUnderSiege=true; Hour();
Check(oldVacancy.Governor==null,"siege guard survives 0.2 import");
oldVacancy.Settlement.IsUnderSiege=false; Hour(); Hour();
Check(oldVacancy.Governor!=null && Hero.Created==prior+2,"0.2 dismissed seat refills exactly once");
var beforeLegacy=Hero.Created;
var legacy = new Store(); var oldAgents = new List<Hero>{formal};
legacy.SyncData("acting_governor_created_v1",ref oldAgents); legacy.IsLoading=true;
behavior=Start(); behavior.SyncData(legacy); var empty=Site(); Hour(); Reload(); Hour();
Check(empty.Governor == null && formal.IsActive && Hero.Created == beforeLegacy, "legacy campaign stays paused across reload without roster guessing");

class Store : IDataStore
{
    public bool IsLoading {get;set;}
    readonly Dictionary<string,object> items=new();
    public bool SyncData<T>(string key,ref T value)
    {
        if (IsLoading)
        {
            if (!items.TryGetValue(key,out var stored)) return false;
            value=(T)stored;
        }
        else items[key]=value switch {
            List<Hero> heroes => heroes.ToList(),
            Dictionary<string,int> states => new Dictionary<string,int>(states),
            _ => value };
        return true;
    }
}
namespace TaleWorlds.Core{
public interface IGameStarter{} public class Game{public object GameType=new Campaign();}
public static class MBRandom{public static int RandomInt(int n)=>0;public static int RandomInt(int a,int b)=>a;}
public static class DefaultSkills{public static object Steward=new();}}
namespace TaleWorlds.MountAndBlade{public class MBSubModuleBase{protected virtual void OnGameStart(Game g,IGameStarter s){}}}
namespace TaleWorlds.CampaignSystem.Settlements{public class Settlement{public string StringId=Guid.NewGuid().ToString();public Town Town;public Clan OwnerClan; public bool IsUnderSiege;public object Culture;} public class Town{public static List<Town> AllFiefs=new();public Settlement Settlement=new();public Hero Governor;}}
namespace TaleWorlds.CampaignSystem{
public class Campaign{public static Campaign Current=new();public CampaignBehaviorBase Behavior;public Travel Travel=new();public T GetCampaignBehavior<T>() where T:class=>Travel as T ?? Behavior as T;}
public class CampaignGameStarter:IGameStarter{public CampaignBehaviorBase Behavior;public void AddBehavior(CampaignBehaviorBase b)=>Campaign.Current.Behavior=Behavior=b;}
public interface IDataStore{bool IsLoading {get;} bool SyncData<T>(string k,ref T v);}
public abstract class CampaignBehaviorBase{public abstract void SyncData(IDataStore s);public abstract void RegisterEvents();}
public class Hook{Action listener; public void AddNonSerializedListener(object o,Action a)=>listener+=a;public void Fire()=>listener();}
public static class CampaignEvents{public static GovernorEvent OnGovernorChangedEvent; public static OwnerEvent OnSettlementOwnerChangedEvent=new();public static Hook HourlyTickEvent,DailyTickEvent;public static void Reset(){OnSettlementOwnerChangedEvent=new();OnGovernorChangedEvent=new();HourlyTickEvent=new();DailyTickEvent=new();}}
public class OwnerEvent{Action<Settlement,bool,Hero,Hero,Hero,int> listener;public void AddNonSerializedListener(object o,Action<Settlement,bool,Hero,Hero,Hero,int> a)=>listener+=a;public void Fire(Settlement s,Hero old)=>listener(s,false,null,old,null,0);}
public class GovernorEvent{Action<Town,Hero,Hero> action;public void AddNonSerializedListener(object o,Action<Town,Hero,Hero> a)=>action+=a;public void Fire(Town t,Hero old,Hero next)=>action(t,old,next);}
public class Clan{public Hero Leader {get;set;}public static Clan PlayerClan=new();public List<Hero> Companions=new();public List<Town> Fiefs=new();public List<Hero> Heroes=new();}
public class CampaignTime{public static CampaignTime Now=new();public double ToDays=10;}
public enum Occupation{Wanderer}
public class CharacterObject{public static List<CharacterObject> All=new(){new()};public bool IsTemplate=true;public Occupation Occupation;public object Culture;}
public class Developer{public void SetInitialSkillLevel(object skill,int n){}}
public class Hero{private Clan family;
 public Clan Clan {get=>CompanionOf??family; set{family?.Heroes.Remove(this);family=value;family?.Heroes.Add(this);}}
 public Clan CompanionOf; public Settlement CurrentSettlement;public static int Created;public static Hero MainHero=new(); public Settlement BornSettlement; public bool IsActive=true,IsAlive=true,HiddenInEncyclopedia;public bool IsDisabled=>!IsActive; public enum CharacterStates{Active} public void ChangeState(CharacterStates s){} public Town GovernorOf;public Developer HeroDeveloper=new();}
public static class HeroCreator{public static List<Hero> All=new();public static Hero CreateSpecialHero(CharacterObject c,Settlement s,Clan clan,object o,int age){Hero.Created++; var h=new Hero{BornSettlement=s,Clan=clan}; All.Add(h); return h;}}}
namespace TaleWorlds.CampaignSystem.CampaignBehaviors{
public class GovernorCampaignBehavior { [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] public Hero DailyTickSettlement(Town town)=>town.Governor.Clan.Leader; }
public class BuildingsCampaignBehavior { [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] public Hero DailyTickSettlement(Town town)=>town.Governor.Clan.Leader; }
public interface ITeleportationCampaignBehavior{void GetTargetOfTeleportingHero(Hero h,out bool governor,out bool leader,out object target);}
public class Travel:ITeleportationCampaignBehavior{public Settlement Target;public void GetTargetOfTeleportingHero(Hero h,out bool governor,out bool leader,out object target){governor=true;leader=false;target=Target;}}}
namespace TaleWorlds.CampaignSystem.Actions{
public static class ChangeGovernorAction{public static void Apply(Town t,Hero h){var old=t.Governor;
 if(old!=null)old.GovernorOf=null;
 t.Governor=h?.CurrentSettlement==t.Settlement?h:null;
 if(t.Governor!=null)h.GovernorOf=t;
 if(h?.Clan==Clan.PlayerClan)Campaign.Current.Travel.Target=t.Governor==null?t.Settlement:null;
 CampaignEvents.OnGovernorChangedEvent.Fire(t,old,h);}public static void RemoveGovernorOf(Hero h){Apply(h.GovernorOf,null);}}
public static class TeleportHeroAction{public static void ApplyImmediateTeleportToSettlement(Hero h,Settlement s){h.CurrentSettlement=s;}}
public static class DisableHeroAction{public static void Apply(Hero h){h.CurrentSettlement=null;h.IsActive=false;}}
public static class GiveGoldAction{public static int Paid;public static void ApplyBetweenCharacters(Hero a,Hero b,int n,bool flag)=>Paid+=n;}}

namespace TaleWorlds.Library{public class InformationMessage{public InformationMessage(string message){}}public static class InformationManager{public static void DisplayMessage(InformationMessage m){}}}
