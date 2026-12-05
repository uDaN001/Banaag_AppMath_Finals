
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

    // Fall recovery settings
    private readonly Vector3 startingPosition;
    private readonly float fallThreshold;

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
        float airSpeedMultiplier = 0.5f,
        float fallThreshold = -15f)
    {
        this.world = world;
        this.collision = collision;
        this.cameraFollow = cameraFollow;

        // Save the player's initial position.
        this.position = startPosition;
        this.startingPosition = startPosition;

        this.moveSpeed = moveSpeed;
        this.playerWidth = playerWidth;
        this.playerHeight = playerHeight;
        this.playerDepth = playerDepth;

        this.jumpVelocity = jumpVelocity;
        this.riseGravity = riseGravity;
        this.fallGravity = fallGravity;
        this.maxFallSpeed = maxFallSpeed;
        this.airSpeedMultiplier = airSpeedMultiplier;

        // Configure the fall recovery threshold.
        this.fallThreshold = fallThreshold;
    }

    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0f)
            return;

        ReadJumpInput();

        MoveHorizontal(deltaTime);

        ApplyVerticalMotion(deltaTime);

        // Check whether the player has fallen below the threshold.
        CheckFallRecovery();

        // Update the player's matrix and collision position.
        world.MovePlayer(position);

        // Update camera tracking.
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

        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            input -= 1f;

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            input += 1f;

        // Reduce horizontal movement while airborne.
        float speedMultiplier = grounded ? 1f : airSpeedMultiplier;

        float movement = input * moveSpeed * speedMultiplier * deltaTime;

        if (Mathf.Approximately(movement, 0f))
            return;

        Vector3 candidate = position + Vector3.right * movement;

        collision.QueryOverlaps(
            candidate,
            PlayerSize,
            world.PlayerId,
            hits
        );

        foreach (AABBBounds hit in hits)
        {
            if (!IsSolid(hit.Type))
                continue;

            if (movement > 0f)
            {
                candidate.x = Mathf.Min(
                    candidate.x,
                    hit.Min.x - playerWidth * 0.5f
                );
            }
            else
            {
                candidate.x = Mathf.Max(
                    candidate.x,
                    hit.Max.x + playerWidth * 0.5f
                );
            }
        }

        position.x = candidate.x;
    }

    private void ApplyVerticalMotion(float deltaTime)
    {
        float previousBottom = position.y - playerHeight * 0.5f;
        float previousTop = position.y + playerHeight * 0.5f;

        // Apply different gravity when rising and falling.
        float gravity = verticalVelocity > 0f
            ? riseGravity
            : fallGravity;

        verticalVelocity -= gravity * deltaTime;

        verticalVelocity = Mathf.Max(
            verticalVelocity,
            -maxFallSpeed
        );

        Vector3 candidate = position;

        candidate.y += verticalVelocity * deltaTime;

        collision.QueryOverlaps(
            candidate,
            PlayerSize,
            world.PlayerId,
            hits
        );

        grounded = false;

        foreach (AABBBounds hit in hits)
        {
            if (!IsSolid(hit.Type))
                continue;

            // Landing on top of a platform.
            if (verticalVelocity <= 0f &&
                previousBottom >= hit.Max.y - 0.02f)
            {
                candidate.y = hit.Max.y + playerHeight * 0.5f;

                verticalVelocity = 0f;
                grounded = true;
            }
            // Hitting the underside of a platform.
            else if (verticalVelocity > 0f &&
                     previousTop <= hit.Min.y + 0.02f)
            {
                candidate.y = hit.Min.y - playerHeight * 0.5f;

                verticalVelocity = 0f;
            }
        }

        position.y = candidate.y;
    }

    private void CheckFallRecovery()
    {
        // Check if the player's center has fallen below the threshold.
        if (position.y < fallThreshold)
        {
            ReturnToStartingPosition();
        }
    }

    private void ReturnToStartingPosition()
    {
        // Restore the original player position.
        position = startingPosition;

        // Stop all existing movement.
        verticalVelocity = 0f;

        // Require the player to land before jumping again.
        grounded = false;

        Debug.Log("Player fell below the threshold. Returning to starting position.");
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
