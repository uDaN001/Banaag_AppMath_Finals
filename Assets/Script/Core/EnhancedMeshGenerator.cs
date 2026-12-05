using UnityEngine;

public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    public Material material;
    public int instanceCount = 30;

    [Header("Base Cube Dimensions")]
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Player")]
    public float movementSpeed = 8f;
    public float playerStartY = 10f;
    public float jumpVelocity = 16f;
    public float riseGravity = 30f;
    public float fallGravity = 12f;
    public float maxFallSpeed = 20f;
    [Range(0.05f, 1f)] public float airSpeedMultiplier = 0.5f;

    [Header("World Layout")]
    public float constantZPosition = 0f;
    public float minX = -30f;
    public float maxX = 30f;
    public float minY = -10f;
    public float maxY = 20f;

    [Header("Ground")]
    public float groundY = -10f;
    public float groundWidth = 100f;
    public float groundHeight = 1f;
    public float groundDepth = 2f;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;
    public bool useOrthographicCamera = true;
    public float cameraSize = 8f;

    private Mesh cubeMesh;
    private BoxWorld world;
    private CollisionManager collision;
    private PlayerController player;
    private InstancedBoxRenderer rendererSystem;

    private void Start()
    {
        if (material == null)
        {
            Debug.LogError("EnhancedMeshGenerator: Assign an instancing-compatible material.");
            enabled = false;
            return;
        }

        if (width <= 0f || height <= 0f || depth <= 0f)
        {
            Debug.LogError("EnhancedMeshGenerator: Cube dimensions must be positive.");
            enabled = false;
            return;
        }

        SetupCamera();

        cubeMesh = CubeMeshBuilder.Build(width, height, depth);
        if (cubeMesh == null)
        {
            enabled = false;
            return;
        }

        if (!material.enableInstancing)
            material.enableInstancing = true;

        collision = new CollisionManager();
        world = new BoxWorld(collision, width, height, depth);

        Vector3 playerStart = new Vector3(0f, playerStartY, constantZPosition);
        world.CreatePlayer(playerStart);

        world.CreateGround(
            new Vector3(0f, groundY, constantZPosition),
            groundWidth,
            groundHeight,
            groundDepth
        );

        world.AddPlatform(
            new Vector3(7f, -2f, constantZPosition),
            new Vector3(5f, 1f, 2f)
        );

        world.AddPlatform(
            new Vector3(15f, 3f, constantZPosition),
            new Vector3(5f, 1f, 2f)
        );

        world.SpawnRandomBoxes(
            Mathf.Max(0, instanceCount - 4),
            new Vector2(minX, maxX),
            new Vector2(minY, maxY),
            constantZPosition
        );

        rendererSystem = new InstancedBoxRenderer(cubeMesh, material, gameObject.layer);

        player = new PlayerController(
            world,
            collision,
            cameraFollow,
            playerStart,
            movementSpeed,
            width,
            height,
            depth,
            jumpVelocity,
            riseGravity,
            fallGravity,
            maxFallSpeed,
            airSpeedMultiplier
        );

        Debug.Log("Procedural platformer initialized. Use A/D or arrow keys to move, Space to jump.");
    }

    private void Update()
    {
        if (player == null || rendererSystem == null || world == null)
            return;

        player.Tick(Time.deltaTime);
    }

    private void LateUpdate()
    {
        if (rendererSystem != null && world != null)
            rendererSystem.Render(world.Matrices);
    }

    private void SetupCamera()
    {
        if (cameraFollow == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                mainCamera = cameraObject.AddComponent<Camera>();
                mainCamera.tag = "MainCamera";
            }

            cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
                cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();

            mainCamera.transform.position = new Vector3(0f, 0f, -15f);
            mainCamera.transform.rotation = Quaternion.identity;
            mainCamera.orthographic = useOrthographicCamera;
            mainCamera.orthographicSize = cameraSize;
            mainCamera.nearClipPlane = 0.1f;
            mainCamera.farClipPlane = 100f;
        }

        cameraFollow.offset = new Vector3(0f, 0f, -15f);
        cameraFollow.smoothSpeed = 8f;
        cameraFollow.followX = true;
        cameraFollow.followY = true;
        cameraFollow.followZ = false;
    }

    public void AddRandomBox()
    {
        if (world == null)
            return;

        Vector3 position = new Vector3(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY),
            constantZPosition
        );

        Quaternion rotation = Quaternion.Euler(
            0f, 0f, Random.Range(0f, 360f)
        );

        Vector3 scale = new Vector3(
            Random.Range(0.75f, 2f),
            Random.Range(0.75f, 2f),
            1f
        );

        world.AddBox(position, rotation, scale, EntityType.Obstacle);
    }

    private void OnDestroy()
    {
        collision?.Clear();

        if (cubeMesh != null)
            Destroy(cubeMesh);
    }
}
