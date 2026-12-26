namespace SleveenAdmin.System.Notice.Constants;

public static class NoticeTypes
{
    public const int Announcement = 1;
    public const int Message = 2;
}

public static class NoticeStatus
{
    public const int Draft = 1;
    public const int Published = 2;
}

public static class NoticeCategories
{
    public const string Notice = "notice";
    public const string Todo = "todo";
    public const string Copyto = "copyto";
    public const string Mention = "mention";

    public static string Resolve(string? category, int type)
    {
        if (!string.IsNullOrWhiteSpace(category))
            return category.Trim();
        return type == NoticeTypes.Announcement ? Notice : Notice;
    }
}
