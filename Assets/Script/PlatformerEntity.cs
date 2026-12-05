
using UnityEngine;

[System.Serializable]
public sealed class PlatformerEntity
{
    public int Id;
    public EntityType Type;
    public Vector3 Position;
    public Vector3 Size;
    public Vector3 Velocity;
    public bool Active = true;

    // Enemy patrol data
    public float PatrolMin;
    public float PatrolMax;
    public float PatrolSpeed;
    public int PatrolDirection = 1;

    public PlatformerEntity(
        int id,
        EntityType type,
        Vector3 position,
        Vector3 size)
    {
        Id = id;
        Type = type;
        Position = position;
        Size = size;
    }

    public Vector3 Min => Position - Size * 0.5f;
    public Vector3 Max => Position + Size * 0.5f;
}
