using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BAModAPI;
using BAModAPI.Services;
using BigAmbitions.Mods;
using UnityEngine;

[assembly: AssemblyVersion("1.0.0.0")]
[assembly: RegisterModClass(typeof(SeasonsRig.SeasonsProbeMod))]
namespace SeasonsRig
{
    // Test rig only, never packaged. Writes what the running game shows for Alcware Seasons next to Real Life Overhaul's
    // season to Player.log, and switches seasons_follow_rlo off at 10:00 and on at 12:00 on day 4 through the option's
    // own callback, as the Mods page does. It reads the mods by reflection and patches nothing.
    [ModEntryOnInitializationLoad]
    public sealed class SeasonsProbeMod : IModBigAmbitions
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        const int SwitchDay = 4, OffHour = 10, OnHour = 12;
        static readonly string[] Products = { "ba:itemname_icecream", "ba:itemname_cupofcoffee" };
        string last;
        int lastDay = -1, pageDay = -1;
        bool off, on, failed;
        float next;

        public string[] RelativeAssetBundlePaths { get { return new string[0]; } }

        public Task OnLoadAsync(ModContext context)
        {
            UnityLifecycleProvider.OnUpdate += Tick;
            return Task.FromResult(0);
        }

        public Task OnUnloadAsync()
        {
            UnityLifecycleProvider.OnUpdate -= Tick;
            return Task.FromResult(0);
        }

        static void Say(string text) { Debug.Log("[SeasonsProbe] " + text); }

        static Type Find(string assembly, string type)
        {
            var found = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == assembly);
            return found == null ? null : found.GetType(type, false);
        }

        static object Get(object from, string field) { return from == null ? null : from.GetType().GetField(field, Any).GetValue(from); }

        void Tick()
        {
            if (failed || Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.1f;
            try { Look(); }
            catch (Exception ex) { failed = true; Say("FAILED " + ex); }
        }

        void Look()
        {
            var game = SaveGameManager.Current;
            var type = Find("AlcwareSeasons", "AlcwareSeasons.SeasonController");
            if (game == null || type == null) return;
            var live = UnityEngine.Object.FindObjectOfType(type);
            var state = Get(live, "state");
            if (live == null || state == null || (bool)Get(live, "stopped")) { last = null; return; }

            if (pageDay < 0) { pageDay = game.Day; Page(); }
            if (game.Day == SwitchDay && game.Hour >= OffHour && !off) { off = true; Switch(false); return; }
            if (game.Day == SwitchDay && game.Hour >= OnHour && !on) { on = true; Switch(true); return; }

            var badge = Get(live, "indicatorText") as Component;
            string text = badge == null ? "none yet" : (string)badge.GetType().GetProperty("text").GetValue(badge, null);
            var calendar = Find("RealLifeOverhaul", "RealLifeOverhaul.GameCalendar");
            string rlo = calendar == null ? "not loaded" : calendar.GetMethod("SeasonOf", Any).Invoke(null, new object[] { game.Day }).ToString();
            var snow = Get(live, "snowParticles") as Component;
            bool snowing = snow != null && (bool)snow.GetType().GetProperty("isPlaying").GetValue(snow, null);
            string demand = string.Join(", ", ((IEnumerable)Get(live, "ratios")).Cast<object>()
                .Where(r => Products.Contains(((BigAmbitions.Items.Item)Get(r, "Item")).itemName))
                .Select(r => ((BigAmbitions.Items.Item)Get(r, "Item")).itemName.Substring("ba:itemname_".Length) + " "
                    + ((BigAmbitions.Items.Item)Get(r, "Item")).productSalesRatio.ToString("0.000") + " (own " + ((float)Get(r, "Original")).ToString("0.000") + ")").ToArray());
            string saved = null;
            if (game.modData != null) game.modData.TryGetValue("AlcwareSeasons.calendar.v1", out saved);
            string line = "badge \"" + text + "\", RLO " + rlo + ", snowing " + snowing + ", demand " + demand + ", saved " + (saved ?? "none");
            if (line == last && game.Day == lastDay) return;
            last = line;
            lastDay = game.Day;
            Say("day " + game.Day + " " + game.Hour.ToString("00") + ":" + ((int)game.Minute).ToString("00") + " " + line);
        }

        static ToggleOption Option()
        {
            return OptionsService.RegisteredEntries.Values.Where(p => p != null && p.Options != null).SelectMany(p => p.Options)
                .OfType<ToggleOption>().FirstOrDefault(o => o.Id == "seasons_follow_rlo");
        }

        static void Page()
        {
            var option = Option();
            Say(option == null ? "option seasons_follow_rlo is not registered" : "option seasons_follow_rlo is registered, default " + (option.DefaultValue ? "on" : "off"));
        }

        static void Switch(bool value)
        {
            var option = Option();
            if (option == null) { Say("no option to switch"); return; }
            Say("switching seasons_follow_rlo " + (value ? "on" : "off"));
            option.OnValueChanged(value);
        }
    }
}
