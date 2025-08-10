using UnityEngine;

public class AirMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float baseSpeed = 20f; // Base forward speed (units per second)
    [SerializeField] private bool enableMovement = true; // Toggle movement on/off
    [SerializeField] private Vector3 movementDirection = Vector3.forward; // Which direction is "forward"

    [Header("Turning Settings")]
    [SerializeField] private bool enableTurning = true; // Enable turning based on rotation
    [SerializeField] private float turnSensitivity = 1f; // How much rotation affects turning (0-2)
    [SerializeField] private float maxTurnAngle = 45f; // Maximum angle that affects turning
    [SerializeField] private AnimationCurve turnCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f); // Curve for turn response

    [Header("Ground Height Settings")]
    [SerializeField] private float minGroundHeight = 5f; // Minimum height above ground
    [SerializeField] private bool enforceGroundHeight = true; // Keep plane above ground
    [SerializeField] private LayerMask groundLayerMask = 1; // What counts as "ground"

    [Header("Speed Variation (Future Features)")]
    [SerializeField] private float currentSpeed; // Current actual speed
    [SerializeField] private float minSpeed = 15f; // Minimum speed (for future diving/climbing)
    [SerializeField] private float maxSpeed = 40f; // Maximum speed (for future diving/climbing)

    [Header("References")]
    [SerializeField] private Logger logger;
    [SerializeField] private Rigidbody airplaneRigidbody;
    [SerializeField] private PlayerController playerController; // Reference to get rotation

    [Header("Debug Info")]
    [SerializeField] private float actualVelocity; // Shows actual velocity magnitude
    [SerializeField] private float heightAboveGround; // Current height above ground
    [SerializeField] private bool isAboveMinHeight = true; // Whether plane is above minimum height
    [SerializeField] private float currentRotationAngle = 0f; // Current rotation from PlayerController
    [SerializeField] private float turnInfluence = 0f; // How much rotation is affecting turning (-1 to 1)
    [SerializeField] private Vector3 currentMovementDirection; // Actual movement direction being used

    private void Start()
    {
        // Auto-find Rigidbody if not assigned
        if (airplaneRigidbody == null)
        {
            airplaneRigidbody = GetComponent<Rigidbody>();
            if (airplaneRigidbody == null)
            {
                logger?.Log("WARNING: No Rigidbody found! Adding one automatically.");
                airplaneRigidbody = gameObject.AddComponent<Rigidbody>();
            }
        }

        // Auto-find PlayerController if not assigned
        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
            if (playerController == null)
            {
                playerController = FindObjectOfType<PlayerController>();
            }

            if (playerController == null)
            {
                logger?.Log("WARNING: PlayerController not found! Turning will not work properly.");
                enableTurning = false;
            }
            else
            {
                logger?.Log("PlayerController found and linked for turning.");
            }
        }

        // Set initial speed
        currentSpeed = baseSpeed;
        currentMovementDirection = movementDirection;

        // Configure Rigidbody for airplane physics
        ConfigureRigidbody();

        logger?.Log($"Airplane Movement initialized - Base Speed: {baseSpeed}, Min Height: {minGroundHeight}, Turning: {enableTurning}");
    }

    private void ConfigureRigidbody()
    {
        if (airplaneRigidbody != null)
        {
            // Disable gravity initially (we'll handle altitude manually for now)
            airplaneRigidbody.useGravity = false;

            // Set some reasonable values for airplane physics
            airplaneRigidbody.mass = 1f;
            airplaneRigidbody.linearDamping = 0f;
            airplaneRigidbody.angularDamping = 0f;

            // Freeze rotation on X and Y axes if you want rotation to be controlled only by your PlayerController
            // Uncomment these lines if you want to lock specific rotations:
            // airplaneRigidbody.freezeRotation = true; // Freezes all rotation
            // Or selectively freeze:
            // airplaneRigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY;
        }
    }

    private void FixedUpdate()
    {
        if (!enableMovement) return;

        // Calculate movement direction with turning
        CalculateMovementDirection();

        // Move the airplane forward
        MoveAirplane();

        // Check and enforce ground height
        CheckGroundHeight();

        // Update debug information
        UpdateDebugInfo();
    }

    private void CalculateMovementDirection()
    {
        // Start with base movement direction (normalized)
        currentMovementDirection = movementDirection.normalized;

        // Apply turning if enabled and PlayerController is available
        if (enableTurning && playerController != null)
        {
            // Get current rotation angle from PlayerController
            currentRotationAngle = playerController.GetCurrentRotationAngle();

            // Calculate turn influence based on rotation angle
            float normalizedAngle = Mathf.Clamp(currentRotationAngle, -maxTurnAngle, maxTurnAngle) / maxTurnAngle;

            // Apply turn curve for more natural feel
            float curveValue = turnCurve.Evaluate(Mathf.Abs(normalizedAngle));
            turnInfluence = Mathf.Sign(normalizedAngle) * curveValue * turnSensitivity;

            // Calculate turning by rotating the movement direction
            // Positive rotation (right tilt) should turn right, negative (left tilt) should turn left
            float turnAngleRadians = turnInfluence * Mathf.PI * 0.25f; // Max 45 degree turn

            // Rotate the movement direction vector
            float cos = Mathf.Cos(turnAngleRadians);
            float sin = Mathf.Sin(turnAngleRadians);

            Vector3 originalDirection = movementDirection.normalized;
            currentMovementDirection = new Vector3(
                originalDirection.x * cos - originalDirection.z * sin,
                originalDirection.y,
                originalDirection.x * sin + originalDirection.z * cos
            );

            // Ensure the movement direction is normalized to maintain consistent speed
            currentMovementDirection = currentMovementDirection.normalized;

            // Log turning info occasionally
            if (Mathf.Abs(turnInfluence) > 0.1f && Time.fixedTime % 1f < Time.fixedDeltaTime)
            {
                logger?.Log($"Turning: Angle {currentRotationAngle:F1}°, Influence {turnInfluence:F2}, Direction {currentMovementDirection}");
            }
        }
    }

    private void MoveAirplane()
    {
        if (airplaneRigidbody == null) return;

        // Use the calculated movement direction (which includes turning)
        Vector3 forwardDirection = currentMovementDirection.normalized;

        // Calculate velocity based on current speed
        Vector3 targetVelocity = forwardDirection * currentSpeed;

        // Ensure consistent speed regardless of direction by normalizing
        // This prevents speed increase when turning diagonally
        if (targetVelocity.magnitude > 0)
        {
            targetVelocity = targetVelocity.normalized * currentSpeed;
        }

        // Apply the velocity to the Rigidbody
        airplaneRigidbody.linearVelocity = targetVelocity;
    }

    private void CheckGroundHeight()
    {
        if (!enforceGroundHeight) return;

        // Raycast down to find ground
        RaycastHit hit;
        if (Physics.Raycast(transform.position, Vector3.down, out hit, Mathf.Infinity, groundLayerMask))
        {
            heightAboveGround = hit.distance;

            // Check if we're below minimum height
            if (heightAboveGround < minGroundHeight)
            {
                // Move airplane up to minimum height
                Vector3 correctedPosition = hit.point + Vector3.up * minGroundHeight;
                transform.position = correctedPosition;

                isAboveMinHeight = false;

                if (logger != null)
                {
                    logger.Log($"Airplane altitude corrected - Height above ground: {heightAboveGround:F1}");
                }
            }
            else
            {
                isAboveMinHeight = true;
            }
        }
        else
        {
            // No ground found below
            heightAboveGround = float.PositiveInfinity;
            isAboveMinHeight = true;
        }
    }

    private void UpdateDebugInfo()
    {
        if (airplaneRigidbody != null)
        {
            actualVelocity = airplaneRigidbody.linearVelocity.magnitude;
        }
    }

    // Public methods to control movement
    public void SetBaseSpeed(float newSpeed)
    {
        baseSpeed = Mathf.Clamp(newSpeed, minSpeed, maxSpeed);
        currentSpeed = baseSpeed;
        logger?.Log($"Base speed set to: {baseSpeed}");
    }

    public void SetCurrentSpeed(float newSpeed)
    {
        currentSpeed = Mathf.Clamp(newSpeed, minSpeed, maxSpeed);
        logger?.Log($"Current speed set to: {currentSpeed}");
    }

    public void SetMovementEnabled(bool enabled)
    {
        enableMovement = enabled;

        if (!enabled && airplaneRigidbody != null)
        {
            airplaneRigidbody.linearVelocity = Vector3.zero;
        }

        logger?.Log($"Movement: {(enabled ? "enabled" : "disabled")}");
    }

    public void SetMinGroundHeight(float newHeight)
    {
        minGroundHeight = newHeight;
        logger?.Log($"Minimum ground height set to: {minGroundHeight}");
    }

    public void SetGroundHeightEnforcement(bool enforce)
    {
        enforceGroundHeight = enforce;
        logger?.Log($"Ground height enforcement: {(enforce ? "enabled" : "disabled")}");
    }

    public void SetMovementDirection(Vector3 newDirection)
    {
        movementDirection = newDirection.normalized;
        logger?.Log($"Movement direction set to: {movementDirection}");
    }

    // New turning control methods
    public void SetTurningEnabled(bool enabled)
    {
        enableTurning = enabled;
        logger?.Log($"Turning: {(enabled ? "enabled" : "disabled")}");
    }

    public void SetTurnSensitivity(float sensitivity)
    {
        turnSensitivity = Mathf.Clamp(sensitivity, 0f, 2f);
        logger?.Log($"Turn sensitivity set to: {turnSensitivity}");
    }

    public void SetMaxTurnAngle(float maxAngle)
    {
        maxTurnAngle = Mathf.Clamp(maxAngle, 0f, 90f);
        logger?.Log($"Max turn angle set to: {maxTurnAngle}°");
    }

    public void SetTurnCurve(AnimationCurve curve)
    {
        turnCurve = curve;
        logger?.Log("Turn curve updated");
    }

    // Getter methods
    public float GetCurrentSpeed()
    {
        return currentSpeed;
    }

    public float GetBaseSpeed()
    {
        return baseSpeed;
    }

    public float GetActualVelocity()
    {
        return actualVelocity;
    }

    public float GetHeightAboveGround()
    {
        return heightAboveGround;
    }

    public bool IsAboveMinimumHeight()
    {
        return isAboveMinHeight;
    }

    public Vector3 GetMovementDirection()
    {
        return movementDirection;
    }

    public Vector3 GetCurrentMovementDirection()
    {
        return currentMovementDirection;
    }

    public bool IsMovementEnabled()
    {
        return enableMovement;
    }

    public bool IsTurningEnabled()
    {
        return enableTurning;
    }

    public float GetTurnInfluence()
    {
        return turnInfluence;
    }

    public float GetCurrentRotationAngle()
    {
        return currentRotationAngle;
    }

    public float GetTurnSensitivity()
    {
        return turnSensitivity;
    }

    public float GetMaxTurnAngle()
    {
        return maxTurnAngle;
    }

    // Method to temporarily boost/reduce speed (for future diving/climbing mechanics)
    public void ModifySpeed(float modifier, float duration = 0f)
    {
        float newSpeed = baseSpeed * modifier;
        SetCurrentSpeed(newSpeed);

        if (duration > 0f)
        {
            // Return to base speed after duration (you can implement this with Coroutines later)
            Invoke(nameof(ResetToBaseSpeed), duration);
        }

        logger?.Log($"Speed modified by {modifier}x - New speed: {currentSpeed}");
    }

    private void ResetToBaseSpeed()
    {
        currentSpeed = baseSpeed;
        logger?.Log($"Speed reset to base speed: {baseSpeed}");
    }
}