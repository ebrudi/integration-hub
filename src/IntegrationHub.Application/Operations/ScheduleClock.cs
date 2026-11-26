using System.Globalization;

namespace IntegrationHub.Application.Operations;

/// <summary>Five numeric cron fields, evaluated against UTC instants in an explicit timezone.</summary>
public static class ScheduleClock
{
    public static DateTimeOffset Next(string kind, string expression, string timezone, DateTimeOffset after)
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById(timezone); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException) { throw new ArgumentException("Unknown timezone."); }
        if (kind == "Interval")
        {
            if (!int.TryParse(expression, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds is < 60 or > 86400) throw new ArgumentException("Interval must be 60..86400 seconds.");
            return after.ToUniversalTime().AddSeconds(seconds);
        }
        if (kind != "Cron" || expression.Length > 100) throw new ArgumentException("Schedule kind must be Interval or Cron.");
        var fields = expression.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 5) throw new ArgumentException("Cron requires five numeric fields: minute hour day month weekday.");
        var minutes = Field(fields[0], 0, 59); var hours = Field(fields[1], 0, 23);
        var days = Field(fields[2], 1, 31); var months = Field(fields[3], 1, 12); var weekdays = Field(fields[4], 0, 6);
        var next = DateTimeOffset.FromUnixTimeSeconds(after.ToUnixTimeSeconds() / 60 * 60 + 60);
        // One year plus leap day; impossible expressions fail instead of looping without bound.
        for (var i = 0; i < 527_040; i++, next = next.AddMinutes(1))
        {
            var local = TimeZoneInfo.ConvertTime(next, zone);
            var dayMatches = !fields[2].StartsWith('*') && !fields[4].StartsWith('*')
                ? days.Contains(local.Day) || weekdays.Contains((int)local.DayOfWeek)
                : days.Contains(local.Day) && weekdays.Contains((int)local.DayOfWeek);
            if (minutes.Contains(local.Minute) && hours.Contains(local.Hour) && months.Contains(local.Month) && dayMatches) return next;
        }
        throw new ArgumentException("Cron has no execution within the bounded 366-day search.");
    }

    private static HashSet<int> Field(string text, int min, int max)
    {
        var result = new HashSet<int>();
        foreach (var item in text.Split(','))
        {
            var stepParts = item.Split('/');
            if (stepParts.Length > 2) throw new ArgumentException("Invalid cron step.");
            var step = stepParts.Length == 2 ? Number(stepParts[1], 1, max - min + 1) : 1;
            var range = stepParts[0].Split('-');
            var from = stepParts[0] == "*" ? min : Number(range[0], min, max);
            var to = stepParts[0] == "*" ? max : range.Length == 2 ? Number(range[1], min, max) : stepParts.Length == 2 ? max : from;
            if (range.Length > 2 || from > to) throw new ArgumentException("Invalid cron range.");
            for (var value = from; value <= to; value += step) result.Add(value);
        }
        if (result.Count == 0) throw new ArgumentException("Empty cron field.");
        return result;
    }
    private static int Number(string text, int min, int max) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value >= min && value <= max ? value : throw new ArgumentException("Cron fields require bounded numeric values.");
}
