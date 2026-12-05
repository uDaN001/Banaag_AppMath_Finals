
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Procedural 3D side-scroller using:
/// - Graphics.DrawMeshInstanced
/// - Matrix4x4 transforms
/// - Manual AABB collision
/// - New Input System
/// - TextMeshPro UI
///
/// No Rigidbody, Collider, Unity Physics, or collision callbacks.
/// </summary>
public sealed class PlatformerGame : MonoBehaviour
{
    [Header("Player")]
    [SerializeField]
    private Vector3 playerStart =
        new Vector3(-8f, 2f, 0f);

    [SerializeField]
    private Vector3 playerSize =
        new Vector3(0.8f, 1.4f, 0.8f);

    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float airSpeedMultiplier = 0.5f;
    [SerializeField] private float jumpVelocity = 15f;
    [SerializeField] private float riseGravity = 30f;
    [SerializeField] private float fallGravity = 18f;
    [SerializeField] private float maxFallSpeed = 22f;
    [SerializeField] private float fallRecoveryY = -8f;

    [Header("Health and Powerups")]
    [SerializeField] private int startingHearts = 3;
    [SerializeField] private int maximumHearts = 5;

    [SerializeField] private float damageCooldown = 1f;
    [SerializeField] private float invincibilityDuration = 5f;
    [SerializeField] private float fireballDuration = 12f;

    [SerializeField] private float fireballSpeed = 15f;
    [SerializeField] private float fireballCooldown = 0.45f;

    [Header("Level")]
    [SerializeField] private float goalX = 29f;
    [SerializeField] private float cameraHalfHeight = 7f;
    [SerializeField] private float cameraFollowSpeed = 7f;

    [Header("Rendering")]
    [SerializeField] private Material cubeMaterial;
    [SerializeField] private bool useUnlitMaterial = true;

    // Entity storage
    private readonly List<PlatformerEntity> entities =
        new List<PlatformerEntity>();

    private readonly List<Matrix4x4> batchMatrices =
        new List<Matrix4x4>(1023);

    private readonly List<PlatformerEntity> pendingRemoval =
        new List<PlatformerEntity>();

    // Rendering
    private Mesh cubeMesh;
    private Material runtimeMaterial;
    private Camera gameCamera;

    // UI
    private Canvas canvas;

    private TextMeshProUGUI hpText;
    private TextMeshProUGUI timerText;
    private TextMeshProUGUI statusText;
    private TextMeshProUGUI controlsText;

    // Player
    private int nextId = 1;
    private PlatformerEntity player;

    private int hearts;
    private float verticalVelocity;

    private bool grounded;
    private bool gameOver;
    private bool won;

    // Timers
    private float elapsedTime;
    private float damageProtectionTimer;
    private float invincibilityTimer;
    private float fireballTimer;
    private float fireballShotTimer;

    // Direction
    private int facing = 1;

    private const float Skin = 0.015f;
    private const int BatchSize = 1023;

    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Start()
    {
        maximumHearts = Mathf.Max(1, maximumHearts);

        hearts = Mathf.Clamp(
            startingHearts,
            1,
            maximumHearts
        );

        CreateMeshAndMaterial();
        SetupCamera();
        BuildLevel();
        CreateUI();
        RefreshUI();
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;

        // Restart after game over or victory.
        if ((gameOver || won) &&
            kb != null &&
            kb.rKey.wasPressedThisFrame)
        {
            RestartLevel();
            return;
        }

        if (gameOver || won)
            return;

        float dt = Time.deltaTime;

        elapsedTime += dt;

        damageProtectionTimer =
            Mathf.Max(0f, damageProtectionTimer - dt);

        invincibilityTimer =
            Mathf.Max(0f, invincibilityTimer - dt);

        fireballTimer =
            Mathf.Max(0f, fireballTimer - dt);

        fireballShotTimer =
            Mathf.Max(0f, fireballShotTimer - dt);

        ReadPlayerInput(dt);

        UpdateEnemies(dt);
        UpdateProjectiles(dt);

        HandlePlayerContacts();
        CheckFallRecovery();
        CheckGoal();

        FollowCamera(dt);
        RefreshUI();
    }

    private void LateUpdate()
    {
        RenderEntities();
    }

    private void OnDestroy()
    {
        if (cubeMesh != null)
            Destroy(cubeMesh);

        if (runtimeMaterial != null)
            Destroy(runtimeMaterial);
    }

    // =========================================================
    // MESH AND MATERIAL
    // =========================================================

    private void CreateMeshAndMaterial()
    {
        cubeMesh = new Mesh
        {
            name = "Procedural Instanced Cube"
        };

        Vector3[] vertices =
        {
            new Vector3(-.5f,-.5f,-.5f),
            new Vector3(.5f,-.5f,-.5f),
            new Vector3(.5f,.5f,-.5f),
            new Vector3(-.5f,.5f,-.5f),

            new Vector3(-.5f,-.5f,.5f),
            new Vector3(.5f,-.5f,.5f),
            new Vector3(.5f,.5f,.5f),
            new Vector3(-.5f,.5f,.5f)
        };

        int[] triangles =
        {
            0,2,1, 0,3,2,
            4,5,6, 4,6,7,
            0,1,5, 0,5,4,
            3,7,6, 3,6,2,
            1,2,6, 1,6,5,
            0,4,7, 0,7,3
        };

        cubeMesh.vertices = vertices;
        cubeMesh.triangles = triangles;

        cubeMesh.RecalculateNormals();
        cubeMesh.RecalculateBounds();

        if (cubeMaterial == null)
        {
            Shader shader = Shader.Find(
                useUnlitMaterial
                ? "Universal Render Pipeline/Unlit"
                : "Standard"
            );

            if (shader == null)
                shader = Shader.Find("Unlit/Color");

            runtimeMaterial = new Material(shader);
            runtimeMaterial.color = Color.white;

            cubeMaterial = runtimeMaterial;
        }
        else
        {
            runtimeMaterial = new Material(cubeMaterial);
            cubeMaterial = runtimeMaterial;
        }

        cubeMaterial.enableInstancing = true;
    }

    // =========================================================
    // CAMERA
    // =========================================================

    private void SetupCamera()
    {
        gameCamera = Camera.main;

        if (gameCamera == null)
        {
            GameObject cameraObject =
                new GameObject("Main Camera");

            cameraObject.tag = "MainCamera";

            gameCamera =
                cameraObject.AddComponent<Camera>();
        }

        gameCamera.orthographic = true;
        gameCamera.orthographicSize = cameraHalfHeight;

        gameCamera.transform.position =
            new Vector3(
                playerStart.x,
                playerStart.y,
                -20f
            );

        gameCamera.transform.rotation =
            Quaternion.identity;

        gameCamera.nearClipPlane = 0.1f;
        gameCamera.farClipPlane = 100f;

        gameCamera.backgroundColor =
            new Color(0.08f, 0.1f, 0.15f);
    }

    // =========================================================
    // LEVEL GENERATION
    // =========================================================

    private void BuildLevel()
    {
        entities.Clear();

        // Player
        player = Add(
            EntityType.Player,
            playerStart,
            playerSize
        );

        // Ground
        Add(
            EntityType.Ground,
            new Vector3(2f, -1f, 0f),
            new Vector3(20f, 1f, 2f)
        );

        Add(
            EntityType.Ground,
            new Vector3(25f, -1f, 0f),
            new Vector3(18f, 1f, 2f)
        );

        // Platforms: flat and horizontal.
        Add(
            EntityType.Platform,
            new Vector3(-1f, 2f, 0f),
            new Vector3(4f, .6f, 1.5f)
        );

        Add(
            EntityType.Platform,
            new Vector3(7f, 3.5f, 0f),
            new Vector3(4f, .6f, 1.5f)
        );

        Add(
            EntityType.Platform,
            new Vector3(15f, 2f, 0f),
            new Vector3(5f, .6f, 1.5f)
        );

        Add(
            EntityType.Platform,
            new Vector3(23f, 4f, 0f),
            new Vector3(4f, .6f, 1.5f)
        );

        // Solid obstacles
        Add(
            EntityType.Obstacle,
            new Vector3(4f, .4f, 0f),
            new Vector3(1.4f, 1.8f, 1.2f)
        );

        Add(
            EntityType.Obstacle,
            new Vector3(11f, -.05f, 0f),
            new Vector3(1.4f, 1.9f, 1.2f)
        );

        // Lethal obstacles
        Add(
            EntityType.LethalObstacle,
            new Vector3(18f, -.35f, 0f),
            new Vector3(2.4f, .5f, 1.5f)
        );

        Add(
            EntityType.LethalObstacle,
            new Vector3(26f, -.35f, 0f),
            new Vector3(2.4f, .5f, 1.5f)
        );

        // Enemies
        AddEnemy(
            new Vector3(2f, .2f, 0f),
            -1f, 5f, 2.2f
        );

        AddEnemy(
            new Vector3(13f, .2f, 0f),
            10f, 16f, 2.8f
        );

        AddEnemy(
            new Vector3(21f, 3f, 0f),
            19f, 25f, 1.8f
        );

        // Powerups
        Add(
            EntityType.FireballPickup,
            new Vector3(-2f, 3.2f, 0f),
            new Vector3(.65f, .65f, .65f)
        );

        Add(
            EntityType.ExtraHeartPickup,
            new Vector3(9f, 4.8f, 0f),
            new Vector3(.7f, .7f, .7f)
        );

        Add(
            EntityType.InvincibilityPickup,
            new Vector3(17f, 3.3f, 0f),
            new Vector3(.7f, .7f, .7f)
        );

        // End goal
        Add(
            EntityType.Goal,
            new Vector3(goalX, 1.2f, 0f),
            new Vector3(1f, 3f, 1f)
        );
    }

    private PlatformerEntity Add(
        EntityType type,
        Vector3 position,
        Vector3 size)
    {
        PlatformerEntity entity =
            new PlatformerEntity(
                nextId++,
                type,
                position,
                size
            );

        entities.Add(entity);

        return entity;
    }

    private void AddEnemy(
        Vector3 position,
        float minX,
        float maxX,
        float speed)
    {
        PlatformerEntity enemy = Add(
            EntityType.Enemy,
            position,
            new Vector3(.9f, 1.1f, .8f)
        );

        enemy.PatrolMin = minX;
        enemy.PatrolMax = maxX;
        enemy.PatrolSpeed = speed;
    }

    // =========================================================
    // PLAYER INPUT
    // =========================================================

    private void ReadPlayerInput(float dt)
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        float horizontal = 0f;

        if (keyboard.aKey.isPressed ||
            keyboard.leftArrowKey.isPressed)
        {
            horizontal -= 1f;
        }

        if (keyboard.dKey.isPressed ||
            keyboard.rightArrowKey.isPressed)
        {
            horizontal += 1f;
        }

        if (horizontal != 0f)
        {
            facing = horizontal > 0f ? 1 : -1;
        }

        float speed =
            moveSpeed *
            (grounded ? 1f : airSpeedMultiplier);

        MoveAxis(
            new Vector3(horizontal * speed * dt, 0f, 0f),
            true
        );

        // Jump
        if (
            (
                keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.wKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame
            )
            && grounded
        )
        {
            verticalVelocity = jumpVelocity;
            grounded = false;
        }

        // Fireball shooting
        if (
            keyboard.fKey.wasPressedThisFrame &&
            fireballTimer > 0f &&
            fireballShotTimer <= 0f
        )
        {
            FireProjectile();
            fireballShotTimer = fireballCooldown;
        }

        // Gravity
        float gravity =
            verticalVelocity > 0f
            ? riseGravity
            : fallGravity;

        verticalVelocity -= gravity * dt;

        verticalVelocity =
            Mathf.Max(verticalVelocity, -maxFallSpeed);

        grounded = false;

        MoveAxis(
            new Vector3(0f, verticalVelocity * dt, 0f),
            false
        );

        player.Position = new Vector3(
            player.Position.x,
            player.Position.y,
            0f
        );
    }

    // =========================================================
    // MANUAL AABB COLLISION
    // =========================================================

    private void MoveAxis(
        Vector3 movement,
        bool horizontal)
    {
        if (movement.sqrMagnitude <= 0f)
            return;

        Vector3 candidate =
            player.Position + movement;

        PlatformerEntity hit =
            FindSolidOverlap(candidate, player.Size);

        if (hit == null)
        {
            player.Position = candidate;
            return;
        }

        if (horizontal)
        {
            if (movement.x > 0f)
            {
                player.Position = new Vector3(
                    hit.Min.x - player.Size.x * .5f - Skin,
                    player.Position.y,
                    player.Position.z
                );
            }
            else
            {
                player.Position = new Vector3(
                    hit.Max.x + player.Size.x * .5f + Skin,
                    player.Position.y,
                    player.Position.z
                );
            }
        }
        else
        {
            if (movement.y < 0f)
            {
                player.Position = new Vector3(
                    player.Position.x,
                    hit.Max.y + player.Size.y * .5f + Skin,
                    player.Position.z
                );

                verticalVelocity = 0f;
                grounded = true;
            }
            else
            {
                player.Position = new Vector3(
                    player.Position.x,
                    hit.Min.y - player.Size.y * .5f - Skin,
                    player.Position.z
                );

                verticalVelocity = 0f;
            }
        }
    }

    private PlatformerEntity FindSolidOverlap(
        Vector3 center,
        Vector3 size)
    {
        for (int i = 0; i < entities.Count; i++)
        {
            PlatformerEntity entity = entities[i];

            if (
                !entity.Active ||
                (
                    entity.Type != EntityType.Ground &&
                    entity.Type != EntityType.Platform &&
                    entity.Type != EntityType.Obstacle
                )
            )
            {
                continue;
            }

            if (
                Overlaps(
                    center,
                    size,
                    entity.Position,
                    entity.Size
                )
            )
            {
                return entity;
            }
        }

        return null;
    }

    private static bool Overlaps(
        Vector3 aCenter,
        Vector3 aSize,
        Vector3 bCenter,
        Vector3 bSize)
    {
        Vector3 aMin = aCenter - aSize * .5f;
        Vector3 aMax = aCenter + aSize * .5f;

        Vector3 bMin = bCenter - bSize * .5f;
        Vector3 bMax = bCenter + bSize * .5f;

        return
            aMin.x <= bMax.x &&
            aMax.x >= bMin.x &&
            aMin.y <= bMax.y &&
            aMax.y >= bMin.y &&
            aMin.z <= bMax.z &&
            aMax.z >= bMin.z;
    }

    // =========================================================
    // ENEMY MOVEMENT
    // =========================================================

    private void UpdateEnemies(float dt)
    {
        for (int i = 0; i < entities.Count; i++)
        {
            PlatformerEntity enemy = entities[i];

            if (
                !enemy.Active ||
                enemy.Type != EntityType.Enemy
            )
            {
                continue;
            }

            enemy.Position.x +=
                enemy.PatrolDirection *
                enemy.PatrolSpeed *
                dt;

            if (enemy.Position.x >= enemy.PatrolMax)
            {
                enemy.Position.x = enemy.PatrolMax;
                enemy.PatrolDirection = -1;
            }
            else if (enemy.Position.x <= enemy.PatrolMin)
            {
                enemy.Position.x = enemy.PatrolMin;
                enemy.PatrolDirection = 1;
            }
        }
    }

    // =========================================================
    // FIREBALL PROJECTILES
    // =========================================================

    private void FireProjectile()
    {
        Vector3 spawn =
            player.Position +
            new Vector3(
                facing * (player.Size.x * .7f + .25f),
                .1f,
                0f
            );

        PlatformerEntity projectile = Add(
            EntityType.Projectile,
            spawn,
            new Vector3(.55f, .28f, .35f)
        );

        projectile.Velocity =
            new Vector3(
                facing * fireballSpeed,
                0f,
                0f
            );
    }

    private void UpdateProjectiles(float dt)
    {
        pendingRemoval.Clear();

        for (int i = 0; i < entities.Count; i++)
        {
            PlatformerEntity projectile = entities[i];

            if (
                !projectile.Active ||
                projectile.Type != EntityType.Projectile
            )
            {
                continue;
            }

            // Straight horizontal movement.
            projectile.Position +=
                projectile.Velocity * dt;

            // Remove distant projectiles.
            if (
                Mathf.Abs(
                    projectile.Position.x - player.Position.x
                ) > 45f
            )
            {
                pendingRemoval.Add(projectile);
                continue;
            }

            // Check enemy collision.
            for (int j = 0; j < entities.Count; j++)
            {
                PlatformerEntity target = entities[j];

                if (
                    !target.Active ||
                    target.Type != EntityType.Enemy
                )
                {
                    continue;
                }

                if (
                    Overlaps(
                        projectile.Position,
                        projectile.Size,
                        target.Position,
                        target.Size
                    )
                )
                {
                    pendingRemoval.Add(target);
                    pendingRemoval.Add(projectile);

                    break;
                }
            }
        }

        RemovePending();
    }

    // =========================================================
    // PLAYER CONTACTS AND POWERUPS
    // =========================================================

    private void HandlePlayerContacts()
    {
        for (int i = 0; i < entities.Count; i++)
        {
            PlatformerEntity entity = entities[i];

            if (
                !entity.Active ||
                entity == player
            )
            {
                continue;
            }

            if (
                !Overlaps(
                    player.Position,
                    player.Size,
                    entity.Position,
                    entity.Size
                )
            )
            {
                continue;
            }

            switch (entity.Type)
            {
                case EntityType.LethalObstacle:

                    LoseAllHearts();
                    return;

                case EntityType.Enemy:

                    if (invincibilityTimer > 0f)
                    {
                        entity.Active = false;
                    }
                    else if (damageProtectionTimer <= 0f)
                    {
                        TakeDamage(1);
                    }

                    break;

                case EntityType.FireballPickup:

                    fireballTimer = fireballDuration;
                    entity.Active = false;

                    break;

                case EntityType.ExtraHeartPickup:

                    hearts = Mathf.Min(
                        maximumHearts,
                        hearts + 1
                    );

                    entity.Active = false;

                    break;

                case EntityType.InvincibilityPickup:

                    invincibilityTimer =
                        invincibilityDuration;

                    entity.Active = false;

                    break;
            }
        }
    }

    // =========================================================
    // HEALTH SYSTEM
    // =========================================================

    private void TakeDamage(int amount)
    {
        if (
            invincibilityTimer > 0f ||
            damageProtectionTimer > 0f
        )
        {
            return;
        }

        hearts = Mathf.Max(0, hearts - amount);

        damageProtectionTimer = damageCooldown;

        if (hearts <= 0)
        {
            EndGame(false, "GAME OVER");
        }
    }

    private void LoseAllHearts()
    {
        hearts = 0;

        EndGame(
            false,
            "GAME OVER - LETHAL HAZARD"
        );
    }

    // =========================================================
    // FALL RECOVERY
    // =========================================================

    private void CheckFallRecovery()
    {
        if (player.Position.y >= fallRecoveryY)
            return;

        // Falling always costs one heart.
        hearts = Mathf.Max(0, hearts - 1);

        if (hearts <= 0)
        {
            EndGame(false, "GAME OVER");
            return;
        }

        player.Position = playerStart;

        verticalVelocity = 0f;
        grounded = false;
    }

    // =========================================================
    // GOAL
    // =========================================================

    private void CheckGoal()
    {
        for (int i = 0; i < entities.Count; i++)
        {
            PlatformerEntity entity = entities[i];

            if (
                entity.Active &&
                entity.Type == EntityType.Goal &&
                Overlaps(
                    player.Position,
                    player.Size,
                    entity.Position,
                    entity.Size
                )
            )
            {
                EndGame(true, "YOU WIN!");
                return;
            }
        }
    }

    private void EndGame(
        bool victory,
        string message)
    {
        if (gameOver || won)
            return;

        if (victory)
        {
            won = true;
        }
        else
        {
            gameOver = true;
        }

        if (statusText != null)
        {
            statusText.text =
                message + "\nPress R to restart";
        }
    }

    // =========================================================
    // CAMERA FOLLOW
    // =========================================================

    private void FollowCamera(float dt)
    {
        if (gameCamera == null)
            return;

        Vector3 target = new Vector3(
            player.Position.x + 3f,
            player.Position.y + 2f,
            -20f
        );

        float t =
            1f - Mathf.Exp(-cameraFollowSpeed * dt);

        gameCamera.transform.position =
            Vector3.Lerp(
                gameCamera.transform.position,
                target,
                t
            );
    }

    // =========================================================
    // INSTANCED RENDERING AND DOT PRODUCT CULLING
    // =========================================================

    private void RenderEntities()
    {
        if (
            cubeMesh == null ||
            cubeMaterial == null ||
            gameCamera == null
        )
        {
            return;
        }

        EntityType[] types =
            (EntityType[])System.Enum.GetValues(
                typeof(EntityType)
            );

        foreach (EntityType type in types)
        {
            batchMatrices.Clear();

            for (int i = 0; i < entities.Count; i++)
            {
                PlatformerEntity entity = entities[i];

                if (
                    !entity.Active ||
                    entity.Type != type
                )
                {
                    continue;
                }

                bool visible =
                    IsInsideCameraByDotProduct(
                        entity.Position,
                        entity.Size
                    );

                Vector3 renderScale =
                    visible ? entity.Size : Vector3.zero;

                // All entities use identity rotation.
                // Platforms are therefore explicitly flat
                // and horizontal.
                Quaternion rotation = Quaternion.identity;

                if (entity.Type == EntityType.Platform)
                {
                    rotation = Quaternion.Euler(
                        0f, 0f, 0f
                    );
                }

                Matrix4x4 matrix = Matrix4x4.TRS(
                    entity.Position,
                    rotation,
                    renderScale
                );

                batchMatrices.Add(matrix);

                if (batchMatrices.Count == BatchSize)
                {
                    DrawBatch(type);
                    batchMatrices.Clear();
                }
            }

            if (batchMatrices.Count > 0)
            {
                DrawBatch(type);
            }
        }
    }

    // Dot-product camera visibility test.
    private bool IsInsideCameraByDotProduct(
        Vector3 center,
        Vector3 size)
    {
        Transform cameraTransform =
            gameCamera.transform;

        Vector3 toCenter =
            center - cameraTransform.position;

        float depth = Vector3.Dot(
            toCenter,
            cameraTransform.forward
        );

        if (
            depth < gameCamera.nearClipPlane ||
            depth > gameCamera.farClipPlane
        )
        {
            return false;
        }

        float halfHeight = gameCamera.orthographic
            ? gameCamera.orthographicSize
            : depth * Mathf.Tan(
                gameCamera.fieldOfView *
                .5f *
                Mathf.Deg2Rad
            );

        float halfWidth =
            halfHeight * gameCamera.aspect;

        float x = Vector3.Dot(
            toCenter,
            cameraTransform.right
        );

        float y = Vector3.Dot(
            toCenter,
            cameraTransform.up
        );

        float radiusX = size.x * .5f;
        float radiusY = size.y * .5f;

        return
            x >= -halfWidth - radiusX &&
            x <= halfWidth + radiusX &&
            y >= -halfHeight - radiusY &&
            y <= halfHeight + radiusY;
    }

    // =========================================================
    // ENTITY COLORS
    // =========================================================

    private Color ColorFor(EntityType type)
    {
        switch (type)
        {
            // Player: Green
            case EntityType.Player:
                return Color.green;

            // Environment
            case EntityType.Ground:
                return new Color(
                    0.25f, 0.28f, 0.32f
                );

            // Platforms: White
            case EntityType.Platform:
                return Color.white;

            case EntityType.Obstacle:
                return new Color(
                    0.45f, 0.25f, 0.16f
                );

            case EntityType.LethalObstacle:
                return Color.red;

            // Enemies: Red
            case EntityType.Enemy:
                return Color.red;

            // Powerups: Gold
            case EntityType.FireballPickup:
            case EntityType.ExtraHeartPickup:
            case EntityType.InvincibilityPickup:

                return new Color(
                    1f, 0.75f, 0.05f
                );

            // Fireball projectile: Orange
            case EntityType.Projectile:
                return new Color(
                    1f, 0.35f, 0f
                );

            // Goal
            case EntityType.Goal:
                return new Color(
                    0.2f, 0.9f, 0.35f
                );

            default:
                return Color.white;
        }
    }

    private void DrawBatch(EntityType type)
    {
        cubeMaterial.color = ColorFor(type);

        Graphics.DrawMeshInstanced(
            cubeMesh,
            0,
            cubeMaterial,
            batchMatrices
        );
    }

    // =========================================================
    // TEXTMESHPRO UI
    // =========================================================

    private void CreateUI()
    {
        GameObject canvasObject =
            new GameObject("Platformer HUD");

        canvas = canvasObject.AddComponent<Canvas>();

        canvas.renderMode =
            RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920, 1080);

        canvasObject.AddComponent<GraphicRaycaster>();

        // HP
        hpText = CreateText(
            "HPText",
            new Vector2(20, -20),
            new Vector2(500, 60),
            30,
            TextAlignmentOptions.TopLeft,
            new Vector2(0f, 1f)
        );

        // Timer
        timerText = CreateText(
            "TimerText",
            new Vector2(-20, -20),
            new Vector2(350, 60),
            30,
            TextAlignmentOptions.TopRight,
            new Vector2(1f, 1f)
        );

        // Game status
        statusText = CreateText(
            "StatusText",
            new Vector2(0, -100),
            new Vector2(700, 160),
            38,
            TextAlignmentOptions.Top,
            new Vector2(0.5f, 1f)
        );

        // Controls
        controlsText = CreateText(
            "ControlsText",
            new Vector2(20, 20),
            new Vector2(700, 55),
            20,
            TextAlignmentOptions.BottomLeft,
            new Vector2(0f, 0f)
        );

        controlsText.text =
            "Move: A/D or Arrows   " +
            "Jump: Space   " +
            "Fireball: F   " +
            "Restart: R";
    }

    private TextMeshProUGUI CreateText(
        string objectName,
        Vector2 anchoredPosition,
        Vector2 size,
        int fontSize,
        TextAlignmentOptions alignment,
        Vector2 anchor)
    {
        GameObject go =
            new GameObject(objectName);

        go.transform.SetParent(
            canvas.transform,
            false
        );

        RectTransform rect =
            go.AddComponent<RectTransform>();

        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;

        rect.anchoredPosition =
            anchoredPosition;

        rect.sizeDelta = size;

        TextMeshProUGUI text =
            go.AddComponent<TextMeshProUGUI>();

        text.font = TMP_Settings.defaultFontAsset;

        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;

        text.enableWordWrapping = false;

        return text;
    }

    // =========================================================
    // UI UPDATE
    // =========================================================

    private void RefreshUI()
    {
        if (hpText == null)
            return;

        hpText.text =
            "HP: " + hearts + " / " + maximumHearts +
            (
                invincibilityTimer > 0f
                ? "   INVINCIBLE"
                : ""
            ) +
            (
                fireballTimer > 0f
                ? "   FIREBALL: " +
                  fireballTimer.ToString("0.0") + "s"
                : ""
            );

        timerText.text =
            "TIME: " + FormatTime(elapsedTime);

        if (!gameOver && !won)
        {
            if (statusText != null)
            {
                statusText.text = "";

                if (damageProtectionTimer > 0f)
                {
                    statusText.text =
                        "DAMAGE PROTECTION";
                }
            }
        }
    }

    private string FormatTime(float time)
    {
        int minutes =
            Mathf.FloorToInt(time / 60f);

        int seconds =
            Mathf.FloorToInt(time % 60f);

        return
            minutes.ToString("00") + ":" +
            seconds.ToString("00");
    }

    // =========================================================
    // ENTITY REMOVAL
    // =========================================================

    private void RemovePending()
    {
        for (int i = 0; i < pendingRemoval.Count; i++)
        {
            pendingRemoval[i].Active = false;
        }

        pendingRemoval.Clear();
    }

    // =========================================================
    // RESTART
    // =========================================================

    private void RestartLevel()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager
                .GetActiveScene().buildIndex
        );
    }
}
