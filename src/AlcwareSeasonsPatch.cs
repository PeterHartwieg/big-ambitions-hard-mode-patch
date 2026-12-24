using System;
using System.Collections.Generic;
using System.Reflection;
using HardModePatch.Core;
using HarmonyLib;

namespace HardModePatch
{
    // Alcware - Seasons (3803289067) draws the season and shifts demand for 27 products; Real Life Overhaul's seasons
    // drive its weather, utility use, travel and summer jobs. Alcware counts fixed-length seasons from a spring on day 1,
    // RLO's year begins in midwinter, so in a 60-day year the two agree on 16 days. RLO leads: Alcware works everything out
    // from SeasonState.Phase(day), and the prefix answers that from RLO's calendar for the save's year.
    // RLO is read, never patched, and only in a reviewed build (RloGate). Without one, Alcware keeps its own calendar.
    // Nothing is written to Alcware's save data, so switching the rule off brings its calendar back.
    public sealed class AlcwareSeasonsPatch : ITargetPatch
    {
        // RLO's calendar rule, bound once its assembly has loaded.
        sealed class RloCalendar
        {
            public Func<int, int> Year;
            public Func<int, int, int> Season;
        }

        static readonly string[] SeasonNames = { "Spring", "Summer", "Autumn", "Winter" };
        static RloCalendar rlo;
        static SeasonCalendar calendar;
        // The saved year the calendar was read for, so an unusable one isn't read again every frame.
        static int calendarSaved;
        static bool calendarRead, failed;
        // The year and season length the badge warning was last logged for.
        static int badgeYear, badgeLength;
        static Type controller;
        static AccessTools.FieldRef<object, int> daysPerSeason;
        static FieldInfo lastDay;

        // The prefix is in place, so an unreviewed RLO costs this player something.
        public static bool Applied { get; private set; }

        public TargetInfo Target { get { return Targets.AlcwareSeasons; } }

        public IList<MethodBase> ResolveHooks(Assembly target)
        {
            var state = target.GetType("AlcwareSeasons.SeasonState", false);
            var season = target.GetType("AlcwareSeasons.Season", false);
            controller = target.GetType("AlcwareSeasons.SeasonController", false);
            var length = FieldOf(state, "DaysPerSeason");
            daysPerSeason = length == null ? null : AccessTools.FieldRefAccess<object, int>(length);
            lastDay = FieldOf(controller, "lastDay");
            bool members = daysPerSeason != null && lastDay != null && InOrder(season);
            return new MethodBase[]
            {
                members ? Method(state, "Phase", typeof(double), typeof(int)) : null,
                Method(state, "CurrentSeason", season, typeof(int)),
                Method(state, "DayOfSeason", typeof(int), typeof(int)),
                Method(controller, "OnClock", typeof(void))
            };
        }

        // Phase is replaced. The other three aren't patched but the rule leans on them: both readers must take everything
        // from Phase, and OnClock must apply demand again when lastDay isn't today.
        public IList<ContractCheck> Contracts(Assembly target, IList<MethodBase> hooks)
        {
            return new[]
            {
                new ContractCheck(hooks[0], new Contract("SeasonState.Phase", "96744216cce1eead")),
                new ContractCheck(hooks[1], new Contract("SeasonState.CurrentSeason", "2523115b4ffd7b25")),
                new ContractCheck(hooks[2], new Contract("SeasonState.DayOfSeason", "42b5aa98f1546536")),
                new ContractCheck(hooks[3], new Contract("SeasonController.OnClock", "d9686b39efd006b6"))
            };
        }

        public void Apply(Harmony harmony, Assembly target, IList<MethodBase> hooks)
        {
            harmony.Patch(hooks[0], prefix: new HarmonyMethod(typeof(AlcwareSeasonsPatch), "PhasePrefix"));
            Applied = true;
            Rules.SeasonsFollowRlo.Changed += OnRuleChanged;
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) Bind(assembly);
        }

        public void Revert()
        {
            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            Rules.SeasonsFollowRlo.Changed -= OnRuleChanged;
            Applied = false;
            rlo = null;
            Forget();
        }

        static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args) { Bind(args.LoadedAssembly); }

        static void Bind(Assembly assembly)
        {
            if (rlo != null || assembly == null || assembly.GetName().Name != Targets.RealLifeOverhaul.AssemblyName || !RloGate.Accepts(assembly)) return;
            try
            {
                var rules = assembly.GetType("RealLifeOverhaul.CalendarRules", false);
                var year = Method(rules, "Year", typeof(int), typeof(int));
                var season = Method(rules, "Season", typeof(int), typeof(int), typeof(int));
                if (year == null || season == null || !year.IsStatic || !season.IsStatic)
                {
                    Log.Warn("Alcware Seasons: RLO's CalendarRules.Year or Season not found; Alcware keeps its own calendar.");
                    return;
                }
                Forget();
                rlo = new RloCalendar
                {
                    Year = (Func<int, int>)Delegate.CreateDelegate(typeof(Func<int, int>), year),
                    Season = (Func<int, int, int>)Delegate.CreateDelegate(typeof(Func<int, int, int>), season)
                };
                Log.Info("Alcware Seasons: RLO's calendar found; rule " + (Rules.SeasonsFollowRlo.Enabled ? "on (its seasons follow RLO's)" : "off (it keeps its own)") + ".");
            }
            catch (Exception ex) { Log.Error("Alcware Seasons: RLO's calendar can't be read; Alcware keeps its own: " + ex); }
        }

        static void Forget()
        {
            calendar = null;
            calendarRead = false;
            failed = false;
            badgeYear = badgeLength = 0;
        }

        // Runs several times a frame: past the first call for a year it is a table lookup.
        static bool PhasePrefix(object __instance, int day, ref double __result)
        {
            if (!Rules.SeasonsFollowRlo.Enabled || rlo == null || failed) return true;
            try
            {
                var save = SaveGameManager.Current;
                if (save == null || save.gameVariables == null) return true;
                var year = ForYear(save.gameVariables.daysPerYear);
                if (year == null) return true;
                __result = year.Phase(day);
                TellBadge(year, daysPerSeason(__instance));
                return false;
            }
            catch (Exception ex)
            {
                failed = true;
                Log.Error("Alcware Seasons: following RLO's calendar failed; Alcware keeps its own for this session: " + ex);
                return true;
            }
        }

        static SeasonCalendar ForYear(int saved)
        {
            if (calendarRead && saved == calendarSaved) return calendar;
            int year = rlo.Year(saved);
            calendar = SeasonCalendar.Read(rlo.Season, year);
            calendarSaved = saved;
            calendarRead = true;
            if (calendar == null) Log.Warn("Alcware Seasons: RLO's seasons for a " + year + "-day year aren't four in order; Alcware keeps its own calendar.");
            else
            {
                var lengths = new string[SeasonNames.Length];
                for (int season = 0; season < lengths.Length; season++) lengths[season] = SeasonNames[season] + " " + calendar.LengthOf(season);
                Log.Info("Alcware Seasons: following RLO's " + year + "-day year (" + string.Join(", ", lengths) + " days).");
            }
            return calendar;
        }

        // Alcware's length only scales its badge now. It belongs to the save and the player, so it is reported, not changed.
        static void TellBadge(SeasonCalendar year, int length)
        {
            if (year.Fits(length) || (badgeYear == year.Year && badgeLength == length)) return;
            badgeYear = year.Year;
            badgeLength = length;
            Log.Warn("Alcware Seasons: its Days per season is " + length + ", so the badge's day count skips or repeats days. Set it to "
                + year.SuggestedLength + " for this save's " + year.Year + "-day year. The season itself is right either way.");
        }

        // Snow, leaves, storms, clothing and the badge ask for the season all the time. Demand is applied once a day.
        static void OnRuleChanged(bool on)
        {
            var live = UnityEngine.Object.FindObjectOfType(controller);
            if (live != null) ApplyDemandAgain(live);
        }

        // Alcware's next OnClock sees a new day and applies demand for the season it now reads.
        static void ApplyDemandAgain(object live) { lastDay.SetValue(live, int.MinValue); }

        static bool InOrder(Type season)
        {
            if (season == null || !season.IsEnum || Enum.GetUnderlyingType(season) != typeof(int)) return false;
            var names = Enum.GetNames(season);
            if (names.Length != SeasonNames.Length) return false;
            for (int index = 0; index < names.Length; index++)
                if (Enum.GetName(season, index) != SeasonNames[index]) return false;
            return true;
        }

        static FieldInfo FieldOf(Type type, string name)
        {
            var field = type == null ? null : AccessTools.DeclaredField(type, name);
            return field != null && field.FieldType == typeof(int) && !field.IsStatic ? field : null;
        }

        static MethodInfo Method(Type type, string name, Type returns, params Type[] parameters)
        {
            var method = type == null ? null : AccessTools.DeclaredMethod(type, name, parameters);
            return method != null && method.ReturnType == returns ? method : null;
        }
    }
}
