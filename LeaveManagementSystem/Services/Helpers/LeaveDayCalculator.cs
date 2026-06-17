namespace Services.Helpers;

public static class LeaveDayCalculator
{
    /// <summary>
    /// Counts working days between start and end (inclusive), excluding Saturday and Sunday.
    /// </summary>
    public static int CalculateWorkingDays(DateTime startDate, DateTime endDate)
    {
        var start = startDate.Date;
        var end = endDate.Date;

        if (start > end)
        {
            return 0;
        }

        var count = 0;
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            if (date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            {
                count++;
            }
        }

        return count;
    }
}
