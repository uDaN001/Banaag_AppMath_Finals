using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Regular C# class: no Rigidbody, Collider, or player GameObject required.
public sealed class PlayerController
{
    private readonly BoxWorld world;
    private readonly CollisionManager collision;
    private readonly PlayerCameraFollow cameraFollow;
    private readonly float moveSpeed;
    private readonly float airSpeedMultiplier;
    private readonly float riseGravity;
    private readonly float fallGravity;
    private readonly float jumpVelocity;
    private readonly float maxFallSpeed;
    private readonly float playerWidth;
    private readonly float playerHeight;
    private readonly float playerDepth;

    private readonly List<AABBBounds> hits = new List<AABBBounds>(16);

    private Vector3 position;
    private float verticalVelocity;
    private bool grounded;

    public Vector3 Position => position;
    public bool IsGrounded => grounded;

    public PlayerController(
        BoxWorld world,
        CollisionManager collision,
        PlayerCameraFollow cameraFollow,
        Vector3 startPosition,
        float moveSpeed,
        float playerWidth,
        float playerHeight,
        float playerDepth,
        float jumpVelocity = 16f,
        float riseGravity = 30f,
        float fallGravity = 12f,
        float maxFallSpeed = 20f,
        float airSpeedMultiplier = 0.5f)
    {
        this.world = world;
        this.collision = collision;
        this.cameraFollow = cameraFollow;
        this.position = startPosition;
        this.moveSpeed = moveSpeed;
        this.playerWidth = playerWidth;
        this.playerHeight = playerHeight;
        this.playerDepth = playerDepth;
        this.jumpVelocity = jumpVelocity;
        this.riseGravity = riseGravity;
        this.fallGravity = fallGravity;
        this.maxFallSpeed = maxFallSpeed;
        this.airSpeedMultiplier = airSpeedMultiplier;
    }

    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0f)
            return;

        ReadJumpInput();
        MoveHorizontal(deltaTime);
        ApplyVerticalMotion(deltaTime);

        world.MovePlayer(position);
        cameraFollow?.SetPlayerPosition(position);
    }

    private void ReadJumpInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (grounded && keyboard.spaceKey.wasPressedThisFrame)
        {
            verticalVelocity = jumpVelocity;
            grounded = false;
        }
    }

    private void MoveHorizontal(float deltaTime)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        float input = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input += 1f;

        float speedMultiplier = grounded ? 1f : airSpeedMultiplier;
        float movement = input * moveSpeed * speedMultiplier * deltaTime;

        if (Mathf.Approximately(movement, 0f))
            return;

        Vector3 candidate = position + Vector3.right * movement;
        collision.QueryOverlaps(candidate, PlayerSize, world.PlayerId, hits);

        foreach (AABBBounds hit in hits)
        {
            if (!IsSolid(hit.Type))
                continue;

            if (movement > 0f)
                candidate.x = Mathf.Min(candidate.x, hit.Min.x - playerWidth * 0.5f);
            else
                candidate.x = Mathf.Max(candidate.x, hit.Max.x + playerWidth * 0.5f);
        }

        position.x = candidate.x;
    }

    private void ApplyVerticalMotion(float deltaTime)
    {
        float previousBottom = position.y - playerHeight * 0.5f;
        float previousTop = position.y + playerHeight * 0.5f;

        float gravity = verticalVelocity > 0f ? riseGravity : fallGravity;
        verticalVelocity -= gravity * deltaTime;
        verticalVelocity = Mathf.Max(verticalVelocity, -maxFallSpeed);

        Vector3 candidate = position;
        candidate.y += verticalVelocity * deltaTime;

        collision.QueryOverlaps(candidate, PlayerSize, world.PlayerId, hits);

        grounded = false;

        foreach (AABBBounds hit in hits)
        {
            if (!IsSolid(hit.Type))
                continue;

            if (verticalVelocity <= 0f && previousBottom >= hit.Max.y - 0.02f)
            {
                candidate.y = hit.Max.y + playerHeight * 0.5f;
                verticalVelocity = 0f;
                grounded = true;
            }
            else if (verticalVelocity > 0f && previousTop <= hit.Min.y + 0.02f)
            {
                candidate.y = hit.Min.y - playerHeight * 0.5f;
                verticalVelocity = 0f;
            }
        }

        position.y = candidate.y;
    }

    private bool IsSolid(EntityType type)
    {
        return type == EntityType.Ground ||
               type == EntityType.Platform ||
               type == EntityType.Obstacle ||
               type == EntityType.LethalObstacle;
    }

    private Vector3 PlayerSize => new Vector3(
        playerWidth,
        playerHeight,
        playerDepth
    );
}
