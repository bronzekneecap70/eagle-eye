namespace EagleEye.Core.Tests;

public static class HolidayTests
{
    public static void EasterDates()
    {
        Assert.Equal(new DateOnly(2026, 4, 5), Holidays.EasterSunday(2026));
        Assert.Equal(new DateOnly(2027, 3, 28), Holidays.EasterSunday(2027));
    }

    public static void ThanksgivingDates()
    {
        Assert.Equal(new DateOnly(2026, 11, 26), Holidays.FourthThursdayOfNovember(2026));
    }

    public static void WindowAroundTheDay()
    {
        Assert.Equal(Holiday.Halloween, Holidays.Active(new DateOnly(2026, 10, 24)));
        Assert.Equal(Holiday.None, Holidays.Active(new DateOnly(2026, 10, 23)));
        Assert.Equal(Holiday.Halloween, Holidays.Active(new DateOnly(2026, 11, 1)));
        Assert.Equal(Holiday.None, Holidays.Active(new DateOnly(2026, 11, 2)));
    }

    public static void NearerHolidayWins()
    {
        Assert.Equal(Holiday.Christmas, Holidays.Active(new DateOnly(2026, 12, 26)));
        Assert.Equal(Holiday.NewYear, Holidays.Active(new DateOnly(2026, 12, 30)));
    }

    public static void EveryHolidayHasLines()
    {
        foreach (var h in Enum.GetValues<Holiday>().Where(h => h != Holiday.None))
            Assert.True(TalonLines.ForHoliday(h).Count >= 3, $"{h} has 3 lines");
    }
}
