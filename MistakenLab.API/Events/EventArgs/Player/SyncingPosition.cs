using UnityEngine;

namespace MistakenLab.API.Events.EventArgs.Player;

public class SyncingPositionEventArgs
{
    public Features.Wrappers.Player Player { get; private set; }

    public Vector3 OldPosition { get; private set; }

    public float OldPositionX => OldPosition.x;

    public float OldPositionY => OldPosition.y;

    public float OldPositionZ => OldPosition.z;

    public Vector3 NewPosition { get; set; }

    public float NewPositionX
    {
        get => NewPosition.x;
        set => NewPosition = new Vector3(value, NewPosition.y, NewPosition.z);
    }

    public float NewPositionY
    {
        get => NewPosition.y;
        set => NewPosition = new Vector3(NewPosition.x, value, NewPosition.z);
    }

    public float NewPositionZ
    {
        get => NewPosition.z;
        set => NewPosition = new Vector3(NewPosition.x, NewPosition.y, value);
    }

    public float OldPitch { get; private set; }

    public float OldYaw { get; private set; }

    public float Pitch { get; set; }

    public float Yaw { get; set; }

    public float DeltaDistance { get; private set; }

    public float HorizontalDistance { get; private set; }

    public float VerticalDistance { get; private set; }

    public float DeltaTime { get; private set; }

    public float Speed { get; private set; }

    public float DeltaYaw { get; private set; }

    public float DeltaPitch { get; private set; }

    public bool IsAllowed { get; set; } = true;

    public SyncingPositionEventArgs(
        Features.Wrappers.Player player,
        Vector3 oldPosition,
        Vector3 newPosition,
        float oldPitch,
        float oldYaw,
        float pitch,
        float yaw,
        float deltaTime)
    {
        Reset(player, oldPosition, newPosition, oldPitch, oldYaw, pitch, yaw, deltaTime);
    }

    public void SetNewPosition(float x, float y, float z)
    {
        NewPosition = new Vector3(x, y, z);
    }

    internal void Reset(
        Features.Wrappers.Player player,
        Vector3 oldPosition,
        Vector3 newPosition,
        float oldPitch,
        float oldYaw,
        float pitch,
        float yaw,
        float deltaTime)
    {
        Player = player;
        OldPosition = oldPosition;
        NewPosition = newPosition;
        OldPitch = oldPitch;
        OldYaw = oldYaw;
        Pitch = pitch;
        Yaw = yaw;
        DeltaTime = deltaTime > 0.0001f ? deltaTime : 0.02f;

        float dx = newPosition.x - oldPosition.x;
        float dy = newPosition.y - oldPosition.y;
        float dz = newPosition.z - oldPosition.z;
        HorizontalDistance = Mathf.Sqrt((dx * dx) + (dz * dz));
        VerticalDistance = dy;
        DeltaDistance = Mathf.Sqrt((dx * dx) + (dy * dy) + (dz * dz));
        Speed = DeltaDistance / DeltaTime;
        DeltaYaw = Mathf.Abs(Mathf.DeltaAngle(oldYaw, yaw));
        DeltaPitch = Mathf.Abs(Mathf.DeltaAngle(oldPitch, pitch));
        IsAllowed = true;
    }
}
