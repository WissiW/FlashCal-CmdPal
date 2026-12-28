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
            new CommandItem(new JoinNextMeetingCommand()) { Title = Strings.JoinNextTitle, Subtitle = Strings.JoinNextSubtitle },
            new CommandItem(new AgendaPage()) { Title = Strings.AgendaTitle, Subtitle = Strings.AgendaSubtitle },
            new CommandItem(new CopyFreeSlotsCommand()) { Title = Strings.CopySlotsTitle, Subtitle = Strings.CopySlotsSubtitle },
            new CommandItem(new OpenFlashCalCommand()) { Title = Strings.OpenFlashCalTitle, Subtitle = Strings.OpenFlashCalSubtitle },
        ];
    }
    public override ICommandItem[] TopLevelCommands() => _commands;
}

public sealed partial class JoinNextMeetingCommand : InvokableCommand
{
    public JoinNextMeetingCommand() { Name = Strings.VerbJoin; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override ICommandResult Invoke()
    {
        var agenda = new FlashCalClient().TryGetAgenda();
        if (agenda is null) return CommandResult.ShowToast(Strings.DidNotAnswer);
        var meeting = agenda.Meetings.FirstOrDefault(m => m.End >= DateTimeOffset.Now && m.HasJoinLink);
        return meeting is null ? CommandResult.ShowToast(agenda.State.IsHealthy ? Strings.NoJoinableMeeting : agenda.State.Describe()) :
            CommandResult.ShowToast(new FlashCalClient().Join(meeting.Id).Detail);
    }
}

public sealed partial class CopyFreeSlotsCommand : InvokableCommand
{
    public CopyFreeSlotsCommand() { Name = Strings.VerbCopy; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override ICommandResult Invoke()
    {
        var agenda = new FlashCalClient().TryGetAgenda();
        if (agenda is null) return CommandResult.ShowToast(Strings.DidNotAnswerNoSlots);
        var answer = agenda.FreeSlots;
        if (answer.Kind == FreeSlotsKind.Copy) ClipboardHelper.SetText(answer.TextToCopy);
        return CommandResult.ShowToast(answer.Message);
    }
}

public sealed partial class OpenFlashCalCommand : InvokableCommand
{
    public OpenFlashCalCommand() { Name = Strings.VerbOpen; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override ICommandResult Invoke() => new FlashCalClient().OpenFlashCal() ? CommandResult.ShowToast(Strings.FlashCalOpened) : CommandResult.ShowToast(Strings.FlashCalNotInstalled);
}

public sealed partial class AgendaPage : ListPage
{
    public AgendaPage() { Title = Strings.AgendaTitle; Name = Strings.PageNameAgenda; Icon = IconHelpers.FromRelativePath("Assets\\StoreLogo.png"); }
    public override IListItem[] GetItems()
    {
        var agenda = new FlashCalClient().TryGetAgenda();
        if (agenda is null) return [new ListItem(new NoOpCommand()) { Title = Strings.DidNotAnswerShort, Subtitle = Strings.UnavailableSubtitle }];
        var items = new List<IListItem>();
        if (!agenda.State.IsHealthy) items.Add(new ListItem(new NoOpCommand()) { Title = Strings.SyncHeading(agenda.State.Status), Subtitle = agenda.State.Describe() });
        foreach (var m in agenda.Meetings)
        {
            ICommandItem join = m.HasJoinLink ? new CommandItem(new JoinMeetingCommand(m.Id)) { Title = Strings.JoinMeeting } : new CommandItem(new NoOpCommand()) { Title = Strings.NoJoinLink };
            items.Add(new ListItem(join.Command) { Title = m.Title, Subtitle = $"{When(m.Start)} · {m.CalendarId ?? Strings.CalendarFallback}" });
        }
        return items.ToArray();
    }

    // Compact, human time label: "Today 10:00" / "今天 10:00", "Tomorrow 10:00" / "明天 10:00", otherwise locale date + HH:mm.
    private static string When(DateTimeOffset start)
        => Strings.FormatWhen(start.LocalDateTime, DateTime.Today);
}

public sealed partial class JoinMeetingCommand : InvokableCommand
{
    private readonly string _id;
    public JoinMeetingCommand(string id) { _id = id; Name = Strings.VerbJoin; }
    public override ICommandResult Invoke() => CommandResult.ShowToast(new FlashCalClient().Join(_id).Detail);
}
