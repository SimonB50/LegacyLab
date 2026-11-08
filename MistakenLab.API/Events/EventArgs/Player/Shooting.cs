using UnityEngine;

namespace MistakenLab.API.Events.EventArgs.Player;

public class PlayerShootingEventArgs
{
    public Features.Wrappers.Player Shooter { get; }

    public Features.Wrappers.Player Player => Shooter;

    public Features.Wrappers.Item Weapon { get; }

    public Enums.ItemType WeaponType => Weapon != null ? Weapon.Type : Enums.ItemType.None;

    public Features.Wrappers.Player Target { get; }

    public Vector3 SourcePosition { get; }

    public float SourceX => SourcePosition.x;

    public float SourceY => SourcePosition.y;

    public float SourceZ => SourcePosition.z;

    public Vector3 TargetPosition { get; }

    public float TargetX => TargetPosition.x;

    public float TargetY => TargetPosition.y;

    public float TargetZ => TargetPosition.z;

    public Vector3 Direction { get; }

    public float DirectionX => Direction.x;

    public float DirectionY => Direction.y;

    public float DirectionZ => Direction.z;

    public string Hitbox { get; }

    public float Distance { get; }

    public float AngleToTarget { get; }

    public float ClaimedPositionDesync { get; }

    public bool IsAllowed { get; set; } = true;

    public PlayerShootingEventArgs(
        Features.Wrappers.Player shooter,
        Features.Wrappers.Item weapon,
        Features.Wrappers.Player target = null,
        Vector3 sourcePosition = default,
        Vector3 targetPosition = default,
        Vector3 direction = default,
        string hitbox = null)
    {
        Shooter = shooter;
        Weapon = weapon;
        Target = target;
        SourcePosition = sourcePosition != Vector3.zero ? sourcePosition : (shooter != null ? shooter.Position : Vector3.zero);
        TargetPosition = targetPosition != Vector3.zero ? targetPosition : (target != null ? target.Position : Vector3.zero);
        Direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : (shooter != null ? (shooter.Rotation * Vector3.forward) : Vector3.forward);
        Hitbox = hitbox ?? string.Empty;

        Vector3 referenceTarget = target != null ? target.Position : TargetPosition;
        Vector3 toTarget = referenceTarget - SourcePosition;
        Distance = (target != null || targetPosition != Vector3.zero) ? toTarget.magnitude : 0f;
        AngleToTarget = (target != null || targetPosition != Vector3.zero) && toTarget.sqrMagnitude > 0.0001f
            ? Vector3.Angle(Direction, toTarget.normalized)
            : 0f;
        ClaimedPositionDesync = shooter != null && sourcePosition != Vector3.zero
            ? Vector3.Distance(shooter.Position, sourcePosition)
            : 0f;
    }
}
