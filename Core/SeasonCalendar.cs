using System;

namespace HardModePatch.Core
{
    // One year of Real Life Overhaul's seasons in the form Alcware Seasons counts them: a phase from 0 to just under 4,
    // the season (0 spring, 1 summer, 2 autumn, 3 winter) plus the part of that season gone. The table is read off RLO's
    // own season rule, so its thresholds aren't copied here. RLO's year begins in midwinter: winter runs over the year's
    // end and counts as one season.
    public sealed class SeasonCalendar
    {
        public const int Spring = 0, Summer = 1, Autumn = 2, Winter = 3;
        // RLO's order: 0 winter, 1 spring, 2 summer, 3 autumn.
        const int SeasonsInYear = 4, RloToAlcware = 3;
        // The game offers 60 to 365 days. A year far beyond that is a damaged save, not one to build a table for.
        public const int YearMost = 3650;

        public readonly int Year;
        readonly double[] phases;
        readonly int[] lengths = new int[SeasonsInYear];

        SeasonCalendar(int year) { Year = year; phases = new double[year]; }

        // rloSeason(day, year) is RLO's rule, days counted from 1. Null when what it says isn't four unbroken seasons
        // in order: Alcware's own calendar is better than half of another one.
        public static SeasonCalendar Read(Func<int, int, int> rloSeason, int year)
        {
            if (rloSeason == null || year < SeasonsInYear || year > YearMost) return null;
            var seasons = new int[year];
            for (int index = 0; index < year; index++)
            {
                int season = rloSeason(index + 1, year);
                if (season < 0 || season >= SeasonsInYear) return null;
                seasons[index] = (season + RloToAlcware) % SeasonsInYear;
            }
            // Each day either carries on the day before's season or starts the next one, four times round the year.
            int starts = 0, first = -1;
            for (int index = 0; index < year; index++)
            {
                int before = seasons[(index + year - 1) % year];
                if (seasons[index] == before) continue;
                if (seasons[index] != (before + 1) % SeasonsInYear) return null;
                starts++;
                if (first < 0) first = index;
            }
            if (starts != SeasonsInYear) return null;

            var calendar = new SeasonCalendar(year);
            foreach (int season in seasons) calendar.lengths[season]++;
            int gone = 0;
            for (int step = 0; step < year; step++)
            {
                int index = (first + step) % year;
                gone = step > 0 && seasons[index] == seasons[(index + year - 1) % year] ? gone + 1 : 0;
                calendar.phases[index] = seasons[index] + gone / (double)calendar.lengths[seasons[index]];
            }
            return calendar;
        }

        // Days before the first count as the first, as in RLO.
        public double Phase(int day) { return phases[(Math.Max(1, day) - 1) % Year]; }

        public int LengthOf(int season) { return lengths[season]; }

        // The whole-number season length closest to this calendar's, for Alcware's "Days per season".
        public int SuggestedLength { get { return (Year + SeasonsInYear / 2) / SeasonsInYear; } }

        // Alcware's badge counts [day/days per season]. It skips or repeats days unless its length is the season's own;
        // seasons of one year differ by a day or so, which no single length can fix.
        public bool Fits(int daysPerSeason) { return daysPerSeason == SuggestedLength; }
    }
}
