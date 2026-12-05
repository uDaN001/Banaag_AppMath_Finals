using System.Collections.Generic;
using UnityEngine;

// Owns render matrices and keeps them synchronized with collision records.
public sealed class BoxWorld
{
    public List<Matrix4x4> Matrices { get; } = new List<Matrix4x4>();
    public int PlayerId { get; private set; } = -1;

    private readonly CollisionManager collision;
    private readonly float baseWidth;
    private readonly float baseHeight;
    private readonly float baseDepth;

    private readonly Dictionary<int, int> matrixIndexById =
        new Dictionary<int, int>();

    public BoxWorld(
        CollisionManager collision,
        float width,
        float height,
        float depth)
    {
        this.collision = collision;
        baseWidth = width;
        baseHeight = height;
        baseDepth = depth;
    }

    public void CreatePlayer(Vector3 position)
    {
        PlayerId = AddBox(
            position, Quaternion.identity, Vector3.one,
            EntityType.Player
        );
    }

    public void CreateGround(Vector3 position, float groundWidth, float groundHeight, float groundDepth)
    {
        Vector3 desiredSize = new Vector3(groundWidth, groundHeight, groundDepth);
        Vector3 scale = new Vector3(
            desiredSize.x / baseWidth,
            desiredSize.y / baseHeight,
            desiredSize.z / baseDepth
        );

        AddBox(position, Quaternion.identity, scale, EntityType.Ground);
    }

    public void AddPlatform(Vector3 position, Vector3 desiredSize)
    {
        Vector3 scale = new Vector3(
            desiredSize.x / baseWidth,
            desiredSize.y / baseHeight,
            desiredSize.z / baseDepth
        );

        AddBox(position, Quaternion.identity, scale, EntityType.Platform);
    }

    public void SpawnRandomBoxes(int count, Vector2 xRange, Vector2 yRange, float z)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 position = new Vector3(
                Random.Range(xRange.x, xRange.y),
                Random.Range(yRange.x, yRange.y),
                z
            );

            // Avoid placing a random box directly around the player's spawn.
            if (Mathf.Abs(position.x) < 3f && Mathf.Abs(position.y - 10f) < 3f)
                position.x += 6f;

            Quaternion rotation = Quaternion.Euler(
                0f, 0f, Random.Range(0f, 360f)
            );

            Vector3 scale = new Vector3(
                Random.Range(0.75f, 2f),
                Random.Range(0.75f, 2f),
                1f
            );

            AddBox(position, rotation, scale, EntityType.Obstacle);
        }
    }

    public int AddBox(
        Vector3 position,
        Quaternion rotation,
        Vector3 scale,
        EntityType type)
    {
        Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);
        Vector3 colliderSize = CalculateRotatedAABBSize(scale, rotation);

        int id = collision.RegisterCollider(position, colliderSize, type);
        collision.UpdateMatrix(id, matrix);

        matrixIndexById[id] = Matrices.Count;
        Matrices.Add(matrix);

        return id;
    }

    public void MovePlayer(Vector3 position)
    {
        UpdateEntityTransform(PlayerId, position, Quaternion.identity, Vector3.one);
    }

    public void UpdateEntityTransform(
        int id,
        Vector3 position,
        Quaternion rotation,
        Vector3 scale)
    {
        if (!matrixIndexById.TryGetValue(id, out int index))
            return;

        Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, scale);
        Vector3 colliderSize = CalculateRotatedAABBSize(scale, rotation);

        Matrices[index] = matrix;
        collision.UpdateCollider(id, position, colliderSize);
        collision.UpdateMatrix(id, matrix);
    }

    public bool TryGetPosition(int id, out Vector3 position)
    {
        position = Vector3.zero;

        if (!matrixIndexById.TryGetValue(id, out int index))
            return false;

        position = Matrices[index].GetPosition();
        return true;
    }

    public bool RemoveBox(int id)
    {
        if (!matrixIndexById.TryGetValue(id, out int index))
            return false;

        int lastIndex = Matrices.Count - 1;
        int lastId = -1;

        foreach (KeyValuePair<int, int> pair in matrixIndexById)
        {
            if (pair.Value == lastIndex)
            {
                lastId = pair.Key;
                break;
            }
        }

        if (index != lastIndex && lastId >= 0)
        {
            Matrices[index] = Matrices[lastIndex];
            matrixIndexById[lastId] = index;
        }

        Matrices.RemoveAt(lastIndex);
        matrixIndexById.Remove(id);
        collision.RemoveCollider(id);

        if (id == PlayerId)
            PlayerId = -1;

        return true;
    }

    private Vector3 CalculateRotatedAABBSize(Vector3 scale, Quaternion rotation)
    {
        Vector3 localSize = new Vector3(
            baseWidth * Mathf.Abs(scale.x),
            baseHeight * Mathf.Abs(scale.y),
            baseDepth * Mathf.Abs(scale.z)
        );

        // Transform the three local half-axis vectors and sum their
        // absolute world components to get the enclosing world AABB.
        Vector3 halfX = rotation * new Vector3(localSize.x * 0.5f, 0f, 0f);
        Vector3 halfY = rotation * new Vector3(0f, localSize.y * 0.5f, 0f);
        Vector3 halfZ = rotation * new Vector3(0f, 0f, localSize.z * 0.5f);

        Vector3 worldExtents = new Vector3(
            Mathf.Abs(halfX.x) + Mathf.Abs(halfY.x) + Mathf.Abs(halfZ.x),
            Mathf.Abs(halfX.y) + Mathf.Abs(halfY.y) + Mathf.Abs(halfZ.y),
            Mathf.Abs(halfX.z) + Mathf.Abs(halfY.z) + Mathf.Abs(halfZ.z)
        );

        return worldExtents * 2f;
    }
}
