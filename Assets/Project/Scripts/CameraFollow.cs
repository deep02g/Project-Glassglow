using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Follow Settings")]
    [SerializeField] private Transform target; // Player to follow
    [SerializeField] private bool followPosition = true; // Follow airplane's position
    [SerializeField] private bool followRotation = true; // Follow airplane's rotation

    [Header("Position Settings")]
    [SerializeField] private Vector3 positionOffset = new Vector3(0, 5, -10); // Offset from airplane
    [SerializeField] private float positionSmoothTime = 0.3f; // How smooth the position following is
    [SerializeField] private bool usePositionSmoothing = true; // Toggle smooth position on/off

    [Header("Rotation Settings")]
    [SerializeField] private float rotationSmoothTime = 0.2f; // How smooth the rotation following is
    [SerializeField] private bool useSmoothing = true; // Toggle smooth rotation on/off

    [Header("Camera Rotation Limits")]
    [SerializeField] private bool useCameraRotationLimits = true;
    [SerializeField] private float maxCameraRotationAngle = 30f; // Maximum rotation angle in degrees
    [SerializeField] private bool showLimitWarnings = true; // Show debug messages when hitting limits

    [Header("References")]
    [SerializeField] private Logger logger;

    [Header("Debug Info")]
    [SerializeField] private float currentRotationVelocity; // Shows current rotation velocity
    [SerializeField] private float currentCameraAngle = 0f; // Current camera rotation angle
    [SerializeField] private bool isAtRotationLimit = false; // Whether camera is at rotation limit
    [SerializeField] private Vector3 currentPositionVelocity; // Shows current position velocity
    [SerializeField] private float distanceToTarget; // Distance to airplane

    // Private variables for smooth following
    private float rotationVelocity;
    private Vector3 positionVelocity;

    void Start()
    {
        // Auto-find the airplane if not assigned
        if (target == null)
        {
            // First try to find AirMovement script
            AirMovement airMovement = FindObjectOfType<AirMovement>();
            if (airMovement != null)
            {
                target = airMovement.transform;
                logger?.Log("Camera automatically found and assigned to AirMovement");
            }
            else
            {
                // Fallback to PlayerController
                PlayerController player = FindObjectOfType<PlayerController>();
                if (player != null)
                {
                    target = player.transform;
                    logger?.Log("Camera automatically found and assigned to PlayerController");
                }
                else
                {
                    logger?.Log("No AirMovement or PlayerController found! Please assign target manually.");
                }
            }
        }

        // Set initial position and rotation if target exists
        if (target != null)
        {
            if (followPosition)
            {
                Vector3 targetPosition = target.position + target.TransformDirection(positionOffset);
                transform.position = targetPosition;
            }

            if (followRotation)
            {
                transform.rotation = target.rotation;
            }
        }

        // Initialize current camera angle
        currentCameraAngle = transform.eulerAngles.z;
        if (currentCameraAngle > 180f)
            currentCameraAngle -= 360f;
    }

    void LateUpdate()
    {
        // LateUpdate ensures camera moves after airplane has moved
        if (target == null) return;

        // Do both position and rotation in one smooth operation
        FollowTarget();

        // Update debug info
        UpdateDebugInfo();
    }

    void FollowTarget()
    {
        // Calculate desired position and rotation in one go
        Vector3 desiredPosition = transform.position;
        Quaternion desiredRotation = transform.rotation;

        // Calculate desired position if following position
        if (followPosition)
        {
            desiredPosition = target.position + target.TransformDirection(positionOffset);
        }

        // Calculate desired rotation if following rotation
        if (followRotation)
        {
            float targetAngle = target.eulerAngles.z;

            // Normalize target angle to -180 to 180 range
            if (targetAngle > 180f)
                targetAngle -= 360f;

            // Apply rotation limits if enabled
            if (useCameraRotationLimits)
            {
                targetAngle = ApplyRotationLimits(targetAngle);
            }

            desiredRotation = Quaternion.Euler(0, 0, targetAngle);
        }

        // Apply position and rotation smoothly
        if ((usePositionSmoothing && followPosition && positionSmoothTime > 0f) ||
            (useSmoothing && followRotation && rotationSmoothTime > 0f))
        {
            // Use smoothing
            if (followPosition && usePositionSmoothing && positionSmoothTime > 0f)
            {
                transform.position = Vector3.SmoothDamp(
                    transform.position,
                    desiredPosition,
                    ref positionVelocity,
                    positionSmoothTime
                );
                currentPositionVelocity = positionVelocity;
            }
            else if (followPosition)
            {
                transform.position = desiredPosition;
                currentPositionVelocity = Vector3.zero;
            }

            if (followRotation && useSmoothing && rotationSmoothTime > 0f)
            {
                // Smooth rotation
                float currentAngle = transform.eulerAngles.z;
                if (currentAngle > 180f)
                    currentAngle -= 360f;

                float targetAngle = desiredRotation.eulerAngles.z;
                if (targetAngle > 180f)
                    targetAngle -= 360f;

                float angleDifference = Mathf.DeltaAngle(currentAngle, targetAngle);
                float newAngle = Mathf.SmoothDampAngle(
                    currentAngle,
                    currentAngle + angleDifference,
                    ref rotationVelocity,
                    rotationSmoothTime
                );

                transform.rotation = Quaternion.Euler(0, 0, newAngle);
                currentRotationVelocity = rotationVelocity;
                currentCameraAngle = newAngle;
            }
            else if (followRotation)
            {
                transform.rotation = desiredRotation;
                currentRotationVelocity = 0f;
                currentCameraAngle = desiredRotation.eulerAngles.z;
                if (currentCameraAngle > 180f)
                    currentCameraAngle -= 360f;
            }
        }
        else
        {
            // Instant following - no smoothing
            if (followPosition)
            {
                transform.position = desiredPosition;
                currentPositionVelocity = Vector3.zero;
            }

            if (followRotation)
            {
                transform.rotation = desiredRotation;
                currentRotationVelocity = 0f;
                currentCameraAngle = desiredRotation.eulerAngles.z;
                if (currentCameraAngle > 180f)
                    currentCameraAngle -= 360f;
            }
        }
    }

    private float ApplyRotationLimits(float targetAngle)
    {
        float limitedAngle = targetAngle;
        bool wasAtLimit = isAtRotationLimit;

        // Apply rotation limits
        if (targetAngle > maxCameraRotationAngle)
        {
            limitedAngle = maxCameraRotationAngle;
            isAtRotationLimit = true;

            if (showLimitWarnings && !wasAtLimit)
            {
                logger?.Log($"Camera rotation limited to maximum: {maxCameraRotationAngle}° (target was {targetAngle:F1}°)");
            }
        }
        else if (targetAngle < -maxCameraRotationAngle)
        {
            limitedAngle = -maxCameraRotationAngle;
            isAtRotationLimit = true;

            if (showLimitWarnings && !wasAtLimit)
            {
                logger?.Log($"Camera rotation limited to minimum: {-maxCameraRotationAngle}° (target was {targetAngle:F1}°)");
            }
        }
        else
        {
            isAtRotationLimit = false;
        }

        return limitedAngle;
    }

    private void UpdateDebugInfo()
    {
        // Normalize current angle for display
        currentCameraAngle = NormalizeAngle(currentCameraAngle);
    }

    private float NormalizeAngle(float angle)
    {
        while (angle > 180f)
            angle -= 360f;
        while (angle < -180f)
            angle += 360f;
        return angle;
    }

    // Public methods to control camera behavior
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        logger?.Log($"Camera target set to: {newTarget.name}");
    }

    public void SetFollowPosition(bool follow)
    {
        followPosition = follow;
        logger?.Log($"Camera position following: {(follow ? "enabled" : "disabled")}");
    }

    public void SetFollowRotation(bool follow)
    {
        followRotation = follow;
        logger?.Log($"Camera rotation following: {(follow ? "enabled" : "disabled")}");
    }

    public void SetPositionOffset(Vector3 newOffset)
    {
        positionOffset = newOffset;
        logger?.Log($"Camera position offset set to: {positionOffset}");
    }

    public void SetPositionSmoothTime(float smoothTime)
    {
        positionSmoothTime = smoothTime;
        logger?.Log($"Position smooth time set to: {smoothTime}");
    }

    public void SetUsePositionSmoothing(bool smooth)
    {
        usePositionSmoothing = smooth;
        logger?.Log($"Position smoothing: {(smooth ? "enabled" : "disabled")}");
    }

    public void SetRotationSmoothTime(float smoothTime)
    {
        rotationSmoothTime = smoothTime;
        logger?.Log($"Rotation smooth time set to: {smoothTime}");
    }

    public void SetUseSmoothing(bool smooth)
    {
        useSmoothing = smooth;
        logger?.Log($"Rotation smoothing: {(smooth ? "enabled" : "disabled")}");
    }

    // New public methods for rotation limits
    public void SetCameraRotationLimits(bool enabled)
    {
        useCameraRotationLimits = enabled;
        logger?.Log($"Camera rotation limits: {(enabled ? "enabled" : "disabled")}");
    }

    public void SetMaxCameraRotationAngle(float maxAngle)
    {
        maxCameraRotationAngle = maxAngle;
        logger?.Log($"Max camera rotation angle set to: {maxAngle}°");
    }

    public void SetShowLimitWarnings(bool show)
    {
        showLimitWarnings = show;
        logger?.Log($"Camera limit warnings: {(show ? "enabled" : "disabled")}");
    }

    // Getter methods
    public Vector3 GetPositionOffset()
    {
        return positionOffset;
    }

    public float GetPositionSmoothTime()
    {
        return positionSmoothTime;
    }

    public bool IsFollowingPosition()
    {
        return followPosition;
    }

    public bool IsFollowingRotation()
    {
        return followRotation;
    }

    public Vector3 GetCurrentPositionVelocity()
    {
        return currentPositionVelocity;
    }

    public float GetDistanceToTarget()
    {
        return distanceToTarget;
    }

    public float GetCurrentCameraAngle()
    {
        return currentCameraAngle;
    }

    public float GetMaxCameraRotationAngle()
    {
        return maxCameraRotationAngle;
    }

    public bool IsCameraRotationLimited()
    {
        return useCameraRotationLimits;
    }

    public bool IsAtCameraRotationLimit()
    {
        return isAtRotationLimit;
    }
}