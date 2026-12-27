namespace SleveenAdmin.Sailflow.Utility;

/// <summary>
/// 全局时限截止时刻：自然日按日历加天；工作日跳过周六、周日（不含节假日表）。
/// </summary>
public static class SailWorkdayCalculator
{
    public const string DayTypeCalendar = "calendar";
    public const string DayTypeWorkday = "workday";

    /// <summary>
    /// 自 <paramref name="startUtc"/> 起增加 <paramref name="days"/> 天，保留时刻。
    /// </summary>
    public static DateTime AddLimitDays(DateTime startUtc, int days, string? dayType)
    {
        if (days <= 0)
            return startUtc;

        if (string.Equals(dayType, DayTypeWorkday, StringComparison.OrdinalIgnoreCase))
            return AddWorkdays(startUtc, days);

        return startUtc.AddDays(days);
    }

    static DateTime AddWorkdays(DateTime start, int days)
    {
        var cursor = start;
        var left = days;
        while (left > 0)
        {
            cursor = cursor.AddDays(1);
            if (cursor.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
                continue;
            left--;
        }
        return cursor;
    }
}
