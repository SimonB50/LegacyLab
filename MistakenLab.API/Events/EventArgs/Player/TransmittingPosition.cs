using UnityEngine;

namespace MistakenLab.API.Events.EventArgs.Player;

public class TransmittingPositionEventArgs
{
    public Features.Wrappers.Player Target { get; private set; }

    public Features.Wrappers.Player Player => Target;

    public Features.Wrappers.Player Receiver { get; private set; }

    public Vector3 Position { get; set; }

    public float PositionX
    {
        get => Position.x;
        set => Position = new Vector3(value, Position.y, Position.z);
    }

    public float PositionY
    {
        get => Position.y;
        set => Position = new Vector3(Position.x, value, Position.z);
    }

    public float PositionZ
    {
        get => Position.z;
        set => Position = new Vector3(Position.x, Position.y, value);
    }

    public float RotationHorizontal { get; set; }

    public bool IsInvisible { get; set; }

    public TransmittingPositionEventArgs(
        Features.Wrappers.Player target,
        Features.Wrappers.Player receiver,
        Vector3 position,
        float rotationHorizontal,
        bool isInvisible = false)
    {
        Reset(target, receiver, position, rotationHorizontal, isInvisible);
    }

    public void SetPosition(float x, float y, float z)
    {
        Position = new Vector3(x, y, z);
    }

    internal void Reset(
        Features.Wrappers.Player target,
        Features.Wrappers.Player receiver,
        Vector3 position,
        float rotationHorizontal,
        bool isInvisible)
    {
        Target = target;
        Receiver = receiver;
        Position = position;
        RotationHorizontal = rotationHorizontal;
        IsInvisible = isInvisible;
    }
}
