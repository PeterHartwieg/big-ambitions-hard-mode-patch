using System;
using System.Linq;
using HardModePatch.Core;
using Xunit;

public class SeasonCalendarTests
{
    // RLO 0.45.0 and 0.49.0's season shares. tools/SeasonsCheck runs the same comparisons against the real DLL.
    static int Rlo(int day, int year)
    {
        float part = ((Math.Max(1, day) - 1) % year) / (float)year;
        return part < 0.17f || part >= 0.92f ? 0 : part < 0.42f ? 1 : part < 0.67f ? 2 : 3;
    }

    static int Season(SeasonCalendar calendar, int day) => (int)calendar.Phase(day);

    [Theory]
    [InlineData(8)]
    [InlineData(60)]
    [InlineData(61)]
    [InlineData(120)]
    [InlineData(365)]
    public void EveryDayIsInRlosSeasonAndCountsUpThroughIt(int year)
    {
        var calendar = SeasonCalendar.Read(Rlo, year)!;
        double last = calendar.Phase(1);
        for (int day = 1; day <= 3 * year; day++)
        {
            double phase = calendar.Phase(day);
            Assert.InRange(phase, 0, 3.9999999);
            Assert.Equal((Rlo(day, year) + 3) % 4, Season(calendar, day));
            if (day > 1)
            {
                // One day on: the same season a day further, or the first day of the next one.
                double step = (phase - last + 4) % 4;
                Assert.Equal(1.0 / calendar.LengthOf((int)last), step, 9);
            }
            last = phase;
        }
        Assert.Equal(year, Enumerable.Range(0, 4).Sum(calendar.LengthOf));
    }

    [Theory]
    [InlineData(1, SeasonCalendar.Winter, 5)]
    [InlineData(11, SeasonCalendar.Winter, 15)]
    [InlineData(12, SeasonCalendar.Spring, 1)]
    [InlineData(26, SeasonCalendar.Spring, 15)]
    [InlineData(27, SeasonCalendar.Summer, 1)]
    [InlineData(41, SeasonCalendar.Summer, 15)]
    [InlineData(42, SeasonCalendar.Autumn, 1)]
    [InlineData(56, SeasonCalendar.Autumn, 15)]
    [InlineData(57, SeasonCalendar.Winter, 1)]
    [InlineData(60, SeasonCalendar.Winter, 4)]
    [InlineData(61, SeasonCalendar.Winter, 5)]
    public void TheSixtyDayYearOfTheSeries(int day, int season, int dayOfSeason)
    {
        var calendar = SeasonCalendar.Read(Rlo, 60)!;
        Assert.Equal(season, Season(calendar, day));
        Assert.Equal(dayOfSeason, (int)Math.Round(calendar.Phase(day) % 1 * 15) + 1);
        Assert.Equal(15, calendar.LengthOf(season));
    }

    [Fact]
    public void DaysBeforeTheFirstCountAsTheFirst()
    {
        var calendar = SeasonCalendar.Read(Rlo, 60)!;
        Assert.Equal(calendar.Phase(1), calendar.Phase(0));
        Assert.Equal(calendar.Phase(1), calendar.Phase(int.MinValue));
        Assert.InRange(calendar.Phase(int.MaxValue), 0, 3.9999999);
    }

    [Fact]
    public void ACalendarThatIsntFourSeasonsInOrderIsRefused()
    {
        Assert.Null(SeasonCalendar.Read(null!, 60));
        Assert.Null(SeasonCalendar.Read((day, year) => 0, 60));                                  // one season
        Assert.Null(SeasonCalendar.Read((day, year) => 4, 60));                                  // unknown season
        Assert.Null(SeasonCalendar.Read((day, year) => -1, 60));
        Assert.Null(SeasonCalendar.Read((day, year) => 3 - (day - 1) * 4 / year, 60));           // backwards
        Assert.Null(SeasonCalendar.Read((day, year) => (day - 1) * 8 / year % 4, 60));           // twice round
        Assert.Null(SeasonCalendar.Read((day, year) => (day - 1) * 3 / year, 60));               // three seasons
        Assert.Null(SeasonCalendar.Read(Rlo, 3));
        Assert.Null(SeasonCalendar.Read(Rlo, 0));
        Assert.Null(SeasonCalendar.Read(Rlo, int.MaxValue));
    }

    [Theory]
    [InlineData(60, 15)]
    [InlineData(61, 15)]
    [InlineData(120, 30)]
    [InlineData(365, 91)]
    public void SuggestsAQuarterOfTheYear(int year, int length)
    {
        var calendar = SeasonCalendar.Read(Rlo, year)!;
        Assert.Equal(length, calendar.SuggestedLength);
        Assert.True(calendar.Fits(length));
        Assert.False(calendar.Fits(length + 1));
    }

    [Fact]
    public void TheRuleIsOnByDefaultForAlcwareSeasons()
    {
        Assert.True(Rules.SeasonsFollowRlo.Default);
        Assert.Same(Targets.AlcwareSeasons, Rules.SeasonsFollowRlo.Target);
        Assert.Contains(Rules.SeasonsFollowRlo, Rules.All);
        Assert.Contains(Targets.AlcwareSeasons, Targets.All);
    }
}
