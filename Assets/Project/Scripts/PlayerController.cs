using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Rotation Settings")]
    [SerializeField] private float baseRotationSpeed = 30f;
    [SerializeField] private float yDifferenceMultiplier = 0.1f; // Changed from xDifferenceMultiplier
    [SerializeField] private float maxRotationSpeed = 150f;
    [SerializeField] private float minYDifferenceForMax = 800f; // Changed from minXDifferenceForMax
    [SerializeField] private bool useRotationLimits = true;
    [SerializeField] private float maxRotationAngle = 120f;

    [Header("Return to Center Settings")]
    [SerializeField] private bool enableReturnToCenter = true;
    [SerializeField] private float returnSpeed = 50f;
    [SerializeField] private float returnDeadzone = 1f;

    [Header("References")]
    [SerializeField] private Controlls inputControl;
    [SerializeField] private Logger logger;

    [Header("Debug Info")]
    [SerializeField] private float currentRotationAngle = 0f;
    [SerializeField] private bool isReturningToCenter = false;
    [SerializeField] private float currentDynamicSpeed = 0f;
    [SerializeField] private string activeRotationCombo = "NONE";

    

    private void Start()
    {
        if (inputControl == null)
        {
            inputControl = Object.FindFirstObjectByType<Controlls>();
            if (inputControl == null)
            {
                Debug.LogWarning("Controlls not found! Please assign it in the inspector or ensure it exists in the scene.");
            }
        }

        // Initialize current rotation angle
        currentRotationAngle = transform.eulerAngles.z;

        // Normalize the angle to -180 to 180 range
        if (currentRotationAngle > 180f)
            currentRotationAngle -= 360f;
    }

    private void Update()
    {
        
        RotateObject();

    }

    private void RotateObject()
    {
        float rotationThisFrame = 0f;
        bool hasActiveInput = false;

        // Get active rotation combination
        activeRotationCombo = inputControl.GetActiveRotationCombination();

        // Check for any rotation combination
        if (activeRotationCombo != "NONE")
        {
            // FIXED: Get the Y-coordinate difference instead of X
            float yDifference = inputControl.GetRotationYDifference();

            // FIXED: Calculate dynamic rotation speed based on Y difference
            float dynamicSpeed = CalculateRotationFromYDifference(yDifference);

            // Determine rotation direction
            if (activeRotationCombo == "RIGHT")
            {
                rotationThisFrame = -dynamicSpeed * Time.deltaTime; // Negative Z for right rotation
                logger.Log($"Rotating RIGHT - Y Diff: {yDifference:F0}, Speed: {dynamicSpeed:F1}");
            }
            else if (activeRotationCombo == "LEFT")
            {
                rotationThisFrame = dynamicSpeed * Time.deltaTime; // Positive Z for left rotation
                logger.Log($"Rotating LEFT - Y Diff: {yDifference:F0}, Speed: {dynamicSpeed:F1}");
            }

            currentDynamicSpeed = dynamicSpeed;
            hasActiveInput = true;
        }

        // Apply rotation or return to center
        if (hasActiveInput)
        {
            isReturningToCenter = false;
            ApplyRotationWithLimits(rotationThisFrame);
        }
        else if (enableReturnToCenter && Mathf.Abs(currentRotationAngle) > returnDeadzone)
        {
            currentDynamicSpeed = returnSpeed;
            ReturnToCenter();
        }
        else
        {
            isReturningToCenter = false;
            currentDynamicSpeed = 0f;
        }
    }

    // FIXED: Calculate rotation speed based on Y-coordinate difference
    private float CalculateRotationFromYDifference(float yDifference)
    {
        // Get absolute value for calculation
        float absYDifference = Mathf.Abs(yDifference);

        // Calculate percentage of how close we are to the max difference
        float normalizedDifference = Mathf.Clamp01(absYDifference / minYDifferenceForMax);

        // Use smooth curve for more natural feel
        float smoothedDifference = Mathf.SmoothStep(0f, 1f, normalizedDifference);

        // Calculate dynamic speed: interpolate between base and max speed
        float dynamicSpeed = Mathf.Lerp(baseRotationSpeed, maxRotationSpeed, smoothedDifference);

        return dynamicSpeed;
    }

    private void ReturnToCenter()
    {
        isReturningToCenter = true;

        // Calculate direction to return (towards 0)
        float directionToCenter = -Mathf.Sign(currentRotationAngle);

        // Calculate rotation amount for this frame
        float returnRotationThisFrame = directionToCenter * returnSpeed * Time.deltaTime;

        // Don't overshoot - if we would cross 0, just go to 0
        if (Mathf.Abs(returnRotationThisFrame) > Mathf.Abs(currentRotationAngle))
        {
            returnRotationThisFrame = -currentRotationAngle; // Go exactly to 0
        }

        // Apply the return rotation
        gameObject.transform.Rotate(0, 0, returnRotationThisFrame);
        currentRotationAngle += returnRotationThisFrame;

        // Stop returning when close enough to center
        if (Mathf.Abs(currentRotationAngle) <= returnDeadzone)
        {
            currentRotationAngle = 0f;
            transform.rotation = Quaternion.Euler(0, 0, 0);
            isReturningToCenter = false;
            logger.Log("Reached center - Return complete");
        }
    }

    private void ApplyRotationWithLimits(float rotationAmount)
    {
        if (useRotationLimits)
        {
            // Calculate what the new rotation would be
            float newRotationAngle = currentRotationAngle + rotationAmount;

            // Check if the new rotation would exceed limits
            if (newRotationAngle > maxRotationAngle)
            {
                rotationAmount = maxRotationAngle - currentRotationAngle;
                newRotationAngle = maxRotationAngle;
            }
            else if (newRotationAngle < -maxRotationAngle)
            {
                rotationAmount = -maxRotationAngle - currentRotationAngle;
                newRotationAngle = -maxRotationAngle;
            }

            // Apply the rotation if there's any valid rotation to apply
            if (Mathf.Abs(rotationAmount) > 0.001f)
            {
                gameObject.transform.Rotate(0, 0, rotationAmount);
                currentRotationAngle = newRotationAngle;
            }
        }
        else
        {
            // No limits - rotate freely
            gameObject.transform.Rotate(0, 0, rotationAmount);
            currentRotationAngle += rotationAmount;
            currentRotationAngle = NormalizeAngle(currentRotationAngle);
        }
    }

    // Normalize angle to -180 to 180 range
    private float NormalizeAngle(float angle)
    {
        while (angle > 180f)
            angle -= 360f;
        while (angle < -180f)
            angle += 360f;
        return angle;
    }

    // Public methods to control rotation limits from other scripts
    public void SetRotationLimits(bool enabled)
    {
        useRotationLimits = enabled;
    }

    public void SetMaxRotationAngle(float maxAngle)
    {
        maxRotationAngle = maxAngle;
    }

    public void ResetRotation()
    {
        transform.rotation = Quaternion.identity;
        currentRotationAngle = 0f;
        isReturningToCenter = false;
    }

    public void SetReturnToCenter(bool enabled)
    {
        enableReturnToCenter = enabled;
    }

    public void SetReturnSpeed(float speed)
    {
        returnSpeed = speed;
    }

    // FIXED: Changed from X to Y difference methods
    public void SetYDifferenceMultiplier(float multiplier)
    {
        yDifferenceMultiplier = multiplier;
        logger.Log($"Y difference multiplier set to: {multiplier}");
    }

    public void SetMinYDifferenceForMax(float minDiff)
    {
        minYDifferenceForMax = minDiff;
        logger.Log($"Min Y difference for max speed set to: {minDiff}");
    }

    // Getter methods
    public float GetCurrentRotationAngle()
    {
        return currentRotationAngle;
    }

    public float GetMaxRotationAngle()
    {
        return maxRotationAngle;
    }

    public bool IsRotationLimited()
    {
        return useRotationLimits;
    }

    public bool IsAtMaxRotation()
    {
        if (!useRotationLimits) return false;
        return Mathf.Abs(currentRotationAngle) >= maxRotationAngle - 0.1f;
    }

    public bool IsReturningToCenter()
    {
        return isReturningToCenter;
    }

    public float GetCurrentDynamicSpeed()
    {
        return currentDynamicSpeed;
    }

    public string GetActiveRotationCombo()
    {
        return activeRotationCombo;
    }
}
