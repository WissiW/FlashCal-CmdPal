using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace FlashCalCmdPal;

[Guid("7B5FDE8B-4C91-4F5C-8F4B-CA9C54C76C1A")]
public sealed partial class FlashCalCmdPalExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent _disposed;
    private readonly FlashCalCommandsProvider _provider = new();
    public FlashCalCmdPalExtension(ManualResetEvent disposed) => _disposed = disposed;
    public object? GetProvider(ProviderType providerType) => providerType == ProviderType.Commands ? _provider : null;
    public void Dispose() => _disposed.Set();
}

public sealed partial class FlashCalCommandsProvider : CommandProvider
{
    private readonly ICommandItem[] _commands;
    public FlashCalCommandsProvider()
    {
        DisplayName = "FlashCal";
        Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png");
        _commands =
        [
            new CommandItem(new JoinNextMeetingCommand()) { Title = "Join next meeting", Subtitle = "Open the current or next meeting in FlashCal" },
            new CommandItem(new AgendaPage()) { Title = "Today and upcoming agenda", Subtitle = "View upcoming meetings from FlashCal" },
            new CommandItem(new CopyFreeSlotsCommand()) { Title = "Copy free slots", Subtitle = "Copy free time calculated by FlashCal" },
            new CommandItem(new OpenFlashCalCommand()) { Title = "Open FlashCal", Subtitle = "Open the FlashCal flyout" },
        ];
    }
    public override ICommandItem[] TopLevelCommands() => _commands;
}

public sealed partial class JoinNextMeetingCommand : InvokableCommand
{
    public JoinNextMeetingCommand() { Name = "Join"; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override ICommandResult Invoke()
    {
        var agenda = new FlashCalClient().TryGetAgenda();
        if (agenda is null) return CommandResult.ShowToast("FlashCal did not answer.");
        var meeting = agenda.Meetings.FirstOrDefault(m => m.End >= DateTimeOffset.Now && m.HasJoinLink);
        return meeting is null ? CommandResult.ShowToast(agenda.State.IsHealthy ? "No current or upcoming meeting with a join link." : agenda.State.Describe()) :
            new FlashCalClient().Join(meeting.Id).Ok ? CommandResult.ShowToast("Opening in FlashCal.") : CommandResult.ShowToast("FlashCal could not join that meeting.");
    }
}

public sealed partial class CopyFreeSlotsCommand : InvokableCommand
{
    public CopyFreeSlotsCommand() { Name = "Copy"; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override ICommandResult Invoke()
    {
        var agenda = new FlashCalClient().TryGetAgenda();
        if (agenda is null) return CommandResult.ShowToast("FlashCal did not answer. Free slots are hidden.");
        if (!agenda.State.IsHealthy || string.IsNullOrWhiteSpace(agenda.FreeSlotsText)) return CommandResult.ShowToast(agenda.State.IsHealthy ? "FlashCal reports no free time in this window." : agenda.State.Describe());
        ClipboardHelper.SetText(agenda.FreeSlotsText);
        return CommandResult.ShowToast("Free slots copied.");
    }
}

public sealed partial class OpenFlashCalCommand : InvokableCommand
{
    public OpenFlashCalCommand() { Name = "Open"; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override ICommandResult Invoke() => new FlashCalClient().OpenFlashCal() ? CommandResult.ShowToast("FlashCal opened.") : CommandResult.ShowToast("FlashCal is not installed.");
}

public sealed partial class AgendaPage : ListPage
{
    public AgendaPage() { Title = "Today and upcoming agenda"; Name = "Agenda"; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override IListItem[] GetItems()
    {
        var agenda = new FlashCalClient().TryGetAgenda();
        if (agenda is null) return [new ListItem(new NoOpCommand()) { Title = "FlashCal did not answer", Subtitle = "Free slots and meetings are unavailable." }];
        var items = new List<IListItem>();
        if (!agenda.State.IsHealthy) items.Add(new ListItem(new NoOpCommand()) { Title = $"Sync: {agenda.State.Status}", Subtitle = agenda.State.Describe() });
        foreach (var m in agenda.Meetings)
        {
            ICommandItem join = m.HasJoinLink ? new CommandItem(new JoinMeetingCommand(m.Id)) { Title = "Join meeting" } : new CommandItem(new NoOpCommand()) { Title = "No join link" };
            items.Add(new ListItem(join.Command) { Title = m.Title, Subtitle = $"{When(m.Start)} · {m.CalendarId ?? "Calendar"}" });
        }
        return items.ToArray();
    }

    // Compact, human time label: "10:00" today, "Tomorrow 10:00", otherwise "Thu 25 Dec 10:00".
    private static string When(DateTimeOffset start)
    {
        var local = start.LocalDateTime;
        var today = DateTime.Today;
        var day = local.Date == today ? "Today"
            : local.Date == today.AddDays(1) ? "Tomorrow"
            : local.ToString("ddd d MMM", System.Globalization.CultureInfo.CurrentCulture);
        return $"{day} {local:HH:mm}";
    }
}

public sealed partial class JoinMeetingCommand : InvokableCommand
{
    private readonly string _id;
    public JoinMeetingCommand(string id) { _id = id; Name = "Join"; }
    public override ICommandResult Invoke() => new FlashCalClient().Join(_id).Ok ? CommandResult.ShowToast("Opening in FlashCal.") : CommandResult.ShowToast("FlashCal could not join that meeting.");
}
