using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Warhead;

public class ChangingWarheadButtonEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public bool CurrentState { get; }

    public bool NewState { get; }

    public bool IsAllowed { get; set; } = true;

    public ChangingWarheadButtonEventArgs(PlayerWrapper player, bool currentState, bool newState)
    {
        this.Player = player;
        this.CurrentState = currentState;
        this.NewState = newState;
    }
}
