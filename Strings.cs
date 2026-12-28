using System.Globalization;

namespace FlashCalCmdPal;

public enum UiLang { En, ZhHans }

/// <summary>
/// UI strings for the Command Palette extension (English and Simplified Chinese beta).
/// Simplified Chinese follows FlashCal's glossary (plan.md / translate/final.md) and is
/// selected only for zh-CN, zh-SG and zh-Hans*; Traditional Chinese (zh-TW, zh-HK, zh-MO,
/// zh-Hant*) stays in English. Copied free-slots text comes straight from FlashCal.exe and
/// is never translated here.
/// </summary>
public static partial class Strings
{
    private static UiLang? _override;

    public static UiLang Current => _override ?? Resolve(CultureInfo.CurrentUICulture.Name);

    /// <summary>Resolves a BCP-47 culture tag to the extension UI language.</summary>
    public static UiLang Resolve(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName)) return UiLang.En;
        string tag = cultureName.Trim().Replace('_', '-').ToLowerInvariant();
        if (tag is "zh-cn" or "zh-sg" or "zh-hans") return UiLang.ZhHans;
        if (tag.StartsWith("zh-hans-", StringComparison.Ordinal)) return UiLang.ZhHans;
        if (tag.StartsWith("zh-cn-", StringComparison.Ordinal) || tag.StartsWith("zh-sg-", StringComparison.Ordinal))
            return UiLang.ZhHans;
        return UiLang.En;
    }

    /// <summary>Scoped override for deterministic unit tests.</summary>
    public static IDisposable UseForTests(UiLang lang)
    {
        var prev = _override;
        _override = lang;
        return new Scope(prev);
    }

    private sealed partial class Scope(UiLang? prev) : IDisposable
    {
        public void Dispose() => _override = prev;
    }

    private static bool Zh => Current == UiLang.ZhHans;

    // Top-level commands
    public static string JoinNextTitle => Zh ? "加入下一场会议" : "Join next meeting";
    public static string JoinNextSubtitle => Zh ? "在 FlashCal 中打开当前或下一场会议" : "Open the current or next meeting in FlashCal";
    public static string AgendaTitle => Zh ? "今日及近期日程" : "Today and upcoming agenda";
    public static string AgendaSubtitle => Zh ? "查看 FlashCal 中即将开始的会议" : "View upcoming meetings from FlashCal";
    public static string CopySlotsTitle => Zh ? "复制空闲时段" : "Copy free slots";
    public static string CopySlotsSubtitle => Zh ? "复制 FlashCal 计算的空闲时段" : "Copy free time calculated by FlashCal";
    public static string OpenFlashCalTitle => Zh ? "打开 FlashCal" : "Open FlashCal";
    public static string OpenFlashCalSubtitle => Zh ? "打开 FlashCal 日历浮窗" : "Open the FlashCal flyout";

    // Short verbs / labels
    public static string VerbJoin => Zh ? "加入" : "Join";
    public static string VerbCopy => Zh ? "复制" : "Copy";
    public static string VerbOpen => Zh ? "打开" : "Open";
    public static string PageNameAgenda => Zh ? "日程" : "Agenda";
    public static string JoinMeeting => Zh ? "加入会议" : "Join meeting";
    public static string NoJoinLink => Zh ? "无加入链接" : "No join link";
    public static string CalendarFallback => Zh ? "日历" : "Calendar";
    public static string Today => Zh ? "今天" : "Today";
    public static string Tomorrow => Zh ? "明天" : "Tomorrow";

    // Agenda timestamps (CLDR zh: "12月23日 周三 10:00", matching FlashCal ZH_DATES[2])
    private static readonly string[] ZhWeekdays = ["周日", "周一", "周二", "周三", "周四", "周五", "周六"];

    public static string FormatWhen(DateTime local, DateTime today)
    {
        string day;
        if (local.Date == today) day = Today;
        else if (local.Date == today.AddDays(1)) day = Tomorrow;
        else if (Zh) day = $"{local.Month}月{local.Day}日 {ZhWeekdays[(int)local.DayOfWeek]}";
        else day = local.ToString("ddd d MMM", CultureInfo.CurrentCulture);
        return $"{day} {local:HH:mm}";
    }

    // Command toasts and status lines
    public static string DidNotAnswer => Zh ? "FlashCal 未响应。" : "FlashCal did not answer.";
    public static string DidNotAnswerShort => Zh ? "FlashCal 未响应" : "FlashCal did not answer";
    public static string DidNotAnswerNoSlots => Zh ? "FlashCal 未响应，已隐藏空闲时段。" : "FlashCal did not answer. Free slots are hidden.";
    public static string UnavailableSubtitle => Zh ? "当前无法获取空闲时段和会议。" : "Free slots and meetings are unavailable.";
    public static string NoJoinableMeeting => Zh ? "当前及即将开始的会议均无加入链接。" : "No current or upcoming meeting with a join link.";
    public static string FlashCalOpened => Zh ? "已打开 FlashCal。" : "FlashCal opened.";
    public static string FlashCalNotInstalled => Zh ? "未安装 FlashCal。" : "FlashCal is not installed.";
    public static string FlashCalNotInstalledLong => Zh
        ? "此电脑未安装 FlashCal。请安装 FlashCal 以查看日历。"
        : "FlashCal is not installed on this PC. Install FlashCal to see your calendar.";
    public static string SyncHeading(string status) => Zh ? $"同步：{status}" : $"Sync: {status}";

    // SyncState.Describe() fallbacks
    public static string SyncOk => Zh ? "日历已是最新。" : "Calendar is up to date.";
    public static string SyncEmpty => Zh ? "尚无日历数据。" : "No calendar data yet.";
    public static string SyncStale => Zh ? "日历数据已过期。" : "Calendar data is out of date.";
    public static string SyncFailed => Zh ? "上次同步失败。" : "The last sync failed.";
    public static string SyncUnknown => Zh ? "同步状态未知。" : "Sync state is unknown.";
    public static string SyncOther(string status) => Zh ? $"同步状态：{status}。" : $"Sync state: {status}.";

    // Free slots toasts (copied text itself stays verbatim from FlashCal.exe)
    public static string FreeSlotsCopied => Zh ? "已复制空闲时段。" : "Free slots copied.";
    public static string NoFreeTimeToday => Zh ? "今天没有剩余空闲时段，未复制内容。" : "No free time left today. Nothing copied.";
    public static string CantTellFreeTime(string reason)
    {
        string r = reason.Trim();
        if (Zh) return string.IsNullOrEmpty(r) ? "当前无法判断你的空闲时段。" : $"当前无法判断你的空闲时段。{r}";
        return string.IsNullOrEmpty(r) ? "Can't tell your free time right now." : $"Can't tell your free time right now. {r}";
    }

    // Join responses
    public static string NoMeetingSelected => Zh ? "未选择会议。" : "No meeting selected.";
    public static string CouldNotStart => Zh ? "无法启动 FlashCal。" : "FlashCal could not be started.";
    public static string JoinOpening => Zh ? "正在 FlashCal 中打开。" : "Opening in FlashCal.";
    public static string JoinNoLink => Zh ? "此会议没有加入链接。" : "This meeting has no join link.";
    public static string JoinRefresh => Zh
        ? "FlashCal 无法打开此会议。请刷新日程后重试。"
        : "FlashCal could not open this meeting. Refresh the agenda and try again.";
    public static string JoinFailed => Zh ? "FlashCal 无法加入该会议。" : "FlashCal could not join that meeting.";
}
