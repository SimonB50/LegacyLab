using System;

using MistakenLab.API.Enums;
using MistakenLab.API.Features.Wrappers;
using UnityEngine;

namespace MistakenLab.API.Features;

/// <summary>
/// Represents a spatial position relative to a facility room.
/// Automatically transforms into world coordinates across all map seeds and layouts.
/// </summary>
public readonly struct RelativePosition : IEquatable<RelativePosition>
{
    private readonly Room _room;
    private readonly RoomType _roomType;

    public RelativePosition(Room room, Vector3 offset, Quaternion rotation = default)
    {
        _room = room;
        _roomType = room?.Type ?? RoomType.Unknown;
        Offset = offset;
        Rotation = rotation;
    }

    public RelativePosition(Room room, float offsetX, float offsetY, float offsetZ)
        : this(room, new Vector3(offsetX, offsetY, offsetZ), default)
    {
    }

    public RelativePosition(Room room, float offsetX, float offsetY, float offsetZ, Quaternion rotation)
        : this(room, new Vector3(offsetX, offsetY, offsetZ), rotation)
    {
    }

    public RelativePosition(RoomType roomType, Vector3 offset, Quaternion rotation = default)
    {
        _room = null;
        _roomType = roomType ?? RoomType.Unknown;
        Offset = offset;
        Rotation = rotation;
    }

    public RelativePosition(RoomType roomType, float offsetX, float offsetY, float offsetZ)
        : this(roomType, new Vector3(offsetX, offsetY, offsetZ), default)
    {
    }

    public RelativePosition(RoomType roomType, float offsetX, float offsetY, float offsetZ, Quaternion rotation)
        : this(roomType, new Vector3(offsetX, offsetY, offsetZ), rotation)
    {
    }

    public RelativePosition(Vector3 worldPosition, Quaternion rotation = default)
    {
        Room found = Room.GetByPosition(worldPosition);
        _room = found;
        _roomType = found?.Type ?? RoomType.Unknown;
        Offset = found != null ? found.InverseTransformPoint(worldPosition) : worldPosition;
        Rotation = rotation;
    }

    public RelativePosition(float x, float y, float z)
        : this(new Vector3(x, y, z))
    {
    }

    public RoomType RoomType => _roomType ?? _room?.Type ?? RoomType.Unknown;

    public Room Room => _room ?? (_roomType != null ? Room.Get(_roomType) : null);

    public Vector3 Offset { get; }

    public Quaternion Rotation { get; }

    public Vector3 Position
    {
        get
        {
            Room currentRoom = Room;
            return currentRoom != null ? currentRoom.TransformPoint(Offset) : Offset;
        }
    }

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public static bool operator ==(RelativePosition left, RelativePosition right) => left.Equals(right);

    public static bool operator !=(RelativePosition left, RelativePosition right) => !left.Equals(right);

    public bool Equals(RelativePosition other)
    {
        return Equals(_roomType, other._roomType) &&
               Offset.Equals(other.Offset) &&
               Rotation.Equals(other.Rotation);
    }

    public override bool Equals(object obj) => obj is RelativePosition other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = _roomType != null ? _roomType.GetHashCode() : 0;
            hash = (hash * 397) ^ Offset.GetHashCode();
            hash = (hash * 397) ^ Rotation.GetHashCode();
            return hash;
        }
    }

    public override string ToString()
    {
        return $"RelativePosition(Room={RoomType.Name}, Offset={Offset}, World={Position})";
    }
}
