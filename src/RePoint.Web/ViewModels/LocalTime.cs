namespace RePoint.Web.ViewModels;

public static class LocalTime
{
    private static readonly TimeZoneInfo Sofia = TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia");
    public static string Display(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utc, DateTimeKind.Utc), Sofia).ToString("dd.MM.yyyy HH:mm");

    public static DateTime? ToUtc(DateTime local)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        return Sofia.IsInvalidTime(local) || Sofia.IsAmbiguousTime(local)
            ? null : TimeZoneInfo.ConvertTimeToUtc(local, Sofia);
    }
}
