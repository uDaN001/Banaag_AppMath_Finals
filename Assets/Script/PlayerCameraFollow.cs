using UnityEngine;

public class PlayerCameraFollow : MonoBehaviour
{
    [Header("Follow")]
    public Vector3 offset = new Vector3(0f, 0f, -15f);
    [Min(0.01f)] public float smoothSpeed = 8f;

    [Header("Axes")]
    public bool followX = true;
    public bool followY = true;
    public bool followZ = false;

    [Header("Constraints")]
    public bool useConstraints;
    public Vector2 xConstraint = new Vector2(-100f, 100f);
    public Vector2 yConstraint = new Vector2(-50f, 100f);

    private Vector3 targetPosition;
    private bool hasTarget;

    public void SetPlayerPosition(Vector3 position)
    {
        targetPosition = position;
        hasTarget = true;
    }

    private void LateUpdate()
    {
        if (!hasTarget)
            return;

        Vector3 desired = transform.position;

        if (followX) desired.x = targetPosition.x + offset.x;
        if (followY) desired.y = targetPosition.y + offset.y;
        if (followZ) desired.z = targetPosition.z + offset.z;

        if (useConstraints)
        {
            desired.x = Mathf.Clamp(desired.x, xConstraint.x, xConstraint.y);
            desired.y = Mathf.Clamp(desired.y, yConstraint.x, yConstraint.y);
        }

        float t = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, t);
    }
}
