using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using HarmonyLib;

// Alcware Seasons' own SeasonState and Real Life Overhaul's own CalendarRules, before and after HMP's patch. With an RLO
// build that isn't reviewed it checks that Alcware keeps its calendar instead. No game launched, engine methods called
// or save read; the save is an uninitialised container holding a day and a year length.
if (args.Length != 4)
{
    Console.Error.WriteLine("Usage: SeasonsCheck <game Managed folder> <HardModePatch.dll> <AlcwareSeasons.dll> <RealLifeOverhaul.dll>");
    return 2;
}
string managed = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    if (new[] { "mscorlib", "System", "System.Core", "netstandard" }.Contains(name.Name)) return null;
    string path = Path.Combine(managed, name.Name + ".dll");
    return File.Exists(path) ? context.LoadFromAssemblyPath(path) : null;
};
Assembly Load(string path) => AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(path));
var patch = Load(args[1]);
var game = Load(Path.Combine(managed, "BigAmbitions.dll"));
var seasons = Load(args[2]);
const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception("FAIL " + name);
    checks++; Console.WriteLine("PASS " + name);
}
Type P(string type) => patch.GetType("HardModePatch." + type, true);

// The loaded save, as the game holds it.
Type gameType = game.GetType("GameInstance", true);
var variablesField = gameType.GetField("gameVariables");
var current = game.GetType("SaveGameManager", true).GetProperty("Current", Any);
void Save(int? year)
{
    object save = null;
    if (year != null)
    {
        save = RuntimeHelpers.GetUninitializedObject(gameType);
        object variables = RuntimeHelpers.GetUninitializedObject(variablesField.FieldType);
        variablesField.FieldType.GetField("daysPerYear").SetValue(variables, year.Value);
        variablesField.SetValue(save, variables);
    }
    current.SetValue(null, save);
}

// Alcware's state with its defaults: 15 days a season, spring on day 1.
Type stateType = seasons.GetType("AlcwareSeasons.SeasonState", true);
object state = Activator.CreateInstance(stateType);
var currentSeason = stateType.GetMethod("CurrentSeason");
var dayOfSeason = stateType.GetMethod("DayOfSeason");
string Alcware(int day) => currentSeason.Invoke(state, new object[] { day }).ToString();
int Badge(int day) => (int)dayOfSeason.Invoke(state, new object[] { day });
string Encoded() => (string)stateType.GetMethod("Encode").Invoke(state, null);
var multiplier = seasons.GetType("AlcwareSeasons.SeasonalProducts", true).GetMethod("Multiplier");
float Demand(string item, int day) => (float)multiplier.Invoke(null, new[] { item, currentSeason.Invoke(state, new object[] { day }), true });

Save(60);
string saved = Encoded();
var own = Enumerable.Range(1, 120).Select(d => (Alcware(d), Badge(d))).ToList();
bool KeepsItsOwn() => Enumerable.Range(1, 120).Select(d => (Alcware(d), Badge(d))).SequenceEqual(own);

// Patched through the patcher, Seasons first: RLO may load after it.
var rule = P("Core.Rules").GetField("SeasonsFollowRlo").GetValue(null);
void Rule(bool on) => rule.GetType().GetField("Enabled").SetValue(rule, on);
var target = P("Core.Targets").GetField("AlcwareSeasons").GetValue(null);
var bridge = Activator.CreateInstance(P("AlcwareSeasonsPatch"));
var patches = Array.CreateInstance(P("ITargetPatch"), 1); patches.SetValue(bridge, 0);
var patcher = Activator.CreateInstance(P("Patcher"), new Harmony("hardmodepatch"), patches);
P("Patcher").GetMethod("Install", Any).Invoke(patcher, new[] { bridge, seasons });
string installed = P("Patcher").GetMethod("StateOf").Invoke(patcher, new[] { target }).ToString();
Check(installed == "Verified", "Alcware Seasons is the reviewed version and is patched");
Check(KeepsItsOwn(), "without Real Life Overhaul, Alcware keeps its own calendar");

var rlo = Load(args[3]);
bool reviewed = (bool)P("RloGate").GetMethod("Accepts").Invoke(null, new object[] { rlo });
var rules = rlo.GetType("RealLifeOverhaul.CalendarRules", true);
var season = (Func<int, int, int>)rules.GetMethod("Season", new[] { typeof(int), typeof(int) }).CreateDelegate(typeof(Func<int, int, int>));
string[] rloNames = { "Winter", "Spring", "Summer", "Autumn" };
string Rlo(int day, int year) => rloNames[season(day, year)];
int before = Enumerable.Range(1, 60).Count(d => own[d - 1].Item1 == Rlo(d, 60));

if (!reviewed)
{
    Check(KeepsItsOwn() && (bool)P("RloGate").GetProperty("Refused").GetValue(null), "an RLO build that isn't reviewed: Alcware keeps its own calendar");
    string message = (string)P("RloGate").GetProperty("Message").GetValue(null);
    Check(message.Contains("calendar for Alcware Seasons"), "the refusal says so");
    Check((bool)P("RloGate").GetMethod("RloRulesOn", Any).Invoke(null, null), "a player with Seasons patched and the rule on gets the notice");
    Rule(false);
    Check(!(bool)P("RloGate").GetMethod("RloRulesOn", Any).Invoke(null, null), "with the rule off there is nothing to tell");
    Console.WriteLine($"SeasonsCheck: {checks} checks passed (unreviewed RLO).");
    return 0;
}

Check(before == 16, $"before: Alcware and RLO agree on {before} of 60 days");
int after = Enumerable.Range(1, 60).Count(d => Alcware(d) == Rlo(d, 60));
Check(after == 60, $"after: they agree on {after} of 60 days");
Check(own[0] == ("Spring", 1) && Alcware(1) == "Winter" && Badge(1) == 5, "day 1 was Spring [1/15] and is Winter [5/15]");
Check(Alcware(11) == "Winter" && Alcware(12) == "Spring" && Badge(12) == 1, "spring starts on day 12, not day 1");
bool counts = true;
for (int day = 2; day <= 240; day++) counts &= Badge(day) == (Alcware(day) == Alcware(day - 1) ? Badge(day - 1) + 1 : 1);
Check(counts, "the badge counts 1 to 15 through every season for four years");
Check(Demand("ba:itemname_icecream", 1) < 1f && Demand("ba:itemname_icecream", 30) > 1f, "ice cream demand is low in RLO's winter and high in its summer");

int wrong = 0;
for (int year = 8; year <= 365; year++)
{
    Save(year);
    for (int day = 1; day <= 2 * year + 1; day++) if (Alcware(day) != Rlo(day, year)) wrong++;
}
Check(wrong == 0, "every day of two years agrees for every year length from 8 to 365");
Save(0);
Check(Enumerable.Range(1, 60).All(d => Alcware(d) == Rlo(d, 60)), "a save with no year length counts as RLO's 60 days");

stateType.GetField("DaysPerSeason").SetValue(state, 7);
Save(60);
Check(Enumerable.Range(1, 60).All(d => Alcware(d) == Rlo(d, 60) && Badge(d) >= 1 && Badge(d) <= 7), "another Days per season scales the badge only");
stateType.GetField("DaysPerSeason").SetValue(state, 15);
Check(Encoded() == saved, "Alcware's save data is untouched");

Rule(false);
Check(KeepsItsOwn(), "rule off: Alcware's own calendar is back at once");
Rule(true);
Check(Alcware(1) == "Winter", "rule on again: RLO's calendar again");
Save(null);
Check(KeepsItsOwn(), "no save loaded: Alcware's own calendar");
Save(60);

// Switching the rule mid-day: the live controller must apply demand again.
Type controllerType = seasons.GetType("AlcwareSeasons.SeasonController", true);
object live = RuntimeHelpers.GetUninitializedObject(controllerType);
var lastDay = controllerType.GetField("lastDay", Any);
lastDay.SetValue(live, 12);
P("AlcwareSeasonsPatch").GetMethod("ApplyDemandAgain", Any).Invoke(null, new[] { live });
Check((int)lastDay.GetValue(live) == int.MinValue, "a switch makes Alcware's next clock tick apply demand again");

P("Patcher").GetMethod("Stop").Invoke(patcher, null);
Check(KeepsItsOwn(), "unloaded: Alcware runs as published");
Console.WriteLine($"SeasonsCheck: {checks} checks passed.");
return 0;
