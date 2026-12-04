namespace LegacyLab.API.Events.EventArgs.Player;

/// <summary>
/// A player sent a report from the in-game report menu (v8+). Raised before the game's own checks (rate limits,
/// reason length, server verification), so some reports are refused by the game afterwards.
/// </summary>
public class PlayerReportingEventArgs
{
    public PlayerReportingEventArgs(Features.Wrappers.Player reporter, Features.Wrappers.Player target, string reason, bool isCheaterReport)
    {
        Reporter = reporter;
        Target = target;
        Reason = reason;
        IsCheaterReport = isCheaterReport;
    }

    public Features.Wrappers.Player Reporter { get; }

    /// <summary>
    /// Gets the reported player.
    /// </summary>
    public Features.Wrappers.Player Target { get; }

    /// <summary>
    /// Gets or sets the reason.
    /// </summary>
    public string Reason { get; set; }

    /// <summary>
    /// Gets a value indicating whether this is a cheater report for Northwood's global moderation; otherwise it is a
    /// report to the server's own staff (v10+; v8-v9 have only cheater reports).
    /// </summary>
    public bool IsCheaterReport { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the game handles the report. A refused report is not sent anywhere.
    /// </summary>
    public bool IsAllowed { get; set; } = true;

    /// <summary>
    /// Gets or sets the message printed in the reporter's console when the report is refused; empty for none.
    /// </summary>
    public string Response { get; set; } = "[REPORTING] Your report has been received.";
}
