using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using InputTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class Controlls : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float minSwipeDistance = 100f;
    [SerializeField] private Logger logger;

    // This dictionary keeps track of all fingers currently touching the screen
    private Dictionary<int, Vector2> fingerStartPositions = new Dictionary<int, Vector2>();
    private Dictionary<int, Vector2> fingerCurrentPositions = new Dictionary<int, Vector2>();
    private Dictionary<int, string> fingerCurrentDirections = new Dictionary<int, string>();
    private Dictionary<int, string> fingerHandSides = new Dictionary<int, string>();

    void OnEnable()
    {
        // Turn on touch input system
        EnhancedTouchSupport.Enable();
        // Listen for touch events
        InputTouch.onFingerDown += OnFingerDown;
        InputTouch.onFingerMove += OnFingerMove;
        InputTouch.onFingerUp += OnFingerUp;
    }

    void OnDisable()
    {
        // Stop listening for touch events and turn off touch system
        InputTouch.onFingerDown -= OnFingerDown;
        InputTouch.onFingerMove -= OnFingerMove;
        InputTouch.onFingerUp -= OnFingerUp;
        EnhancedTouchSupport.Disable();
    }

    // Called when finger touches the screen
    void OnFingerDown(Finger finger)
    {
        // Don't detect swipes if touching UI elements
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(finger.index))
            return;

        // Remember where this finger started touching
        fingerStartPositions[finger.index] = finger.screenPosition;
        fingerCurrentPositions[finger.index] = finger.screenPosition;
        fingerHandSides[finger.index] = GetHandSide(finger.screenPosition);

        logger.Log($"Finger {finger.index} touched at: {finger.screenPosition}");
    }

    // Called when finger moves on screen
    void OnFingerMove(Finger finger)
    {
        // Check if we're tracking this finger
        if (!fingerStartPositions.ContainsKey(finger.index))
            return;

        // Update current position
        fingerCurrentPositions[finger.index] = finger.screenPosition;

        // Check if this is a swipe continuously
        CheckForSwipeContinuous(finger.index);
    }

    // Called when finger leaves the screen
    void OnFingerUp(Finger finger)
    {
        // Check if we recorded where this finger started
        if (!fingerStartPositions.ContainsKey(finger.index))
            return;

        // Clear this finger's data and reset its flags
        string handSide = fingerHandSides[finger.index];
        ResetFlagsForHand(handSide);

        // Remove this finger from our tracking
        fingerStartPositions.Remove(finger.index);
        fingerCurrentPositions.Remove(finger.index);
        fingerCurrentDirections.Remove(finger.index);
        fingerHandSides.Remove(finger.index);

        logger.Log($"Finger lifted - {handSide} flags reset");
    }

    // Continuous swipe detection during finger movement
    void CheckForSwipeContinuous(int fingerIndex)
    {
        Vector2 startPos = fingerStartPositions[fingerIndex];
        Vector2 currentPos = fingerCurrentPositions[fingerIndex];
        string handSide = fingerHandSides[fingerIndex];

        // Calculate how far the finger moved
        Vector2 swipeVector = currentPos - startPos;
        float swipeDistance = swipeVector.magnitude;

        // If finger didn't move far enough, reset flags for this hand
        if (swipeDistance < minSwipeDistance)
        {
            ResetFlagsForHand(handSide);
            fingerCurrentDirections.Remove(fingerIndex);
            return;
        }

        // Figure out which direction the swipe is currently in
        string currentDirection = GetSwipeDirection(swipeVector);

        // Only update if direction changed or it's the first detection
        if (!fingerCurrentDirections.ContainsKey(fingerIndex) ||
            fingerCurrentDirections[fingerIndex] != currentDirection)
        {
            fingerCurrentDirections[fingerIndex] = currentDirection;
            OnSwipeDetectedContinuous(handSide, currentDirection);
        }
    }

    // Reset flags for a specific hand
    void ResetFlagsForHand(string handSide)
    {
        if (handSide == "Left Hand")
        {
            LeftUP = false;
            LeftDown = false;
        }
        else if (handSide == "Right Hand")
        {
            RightUP = false;
            RightDown = false;
        }
    }

    // Determine if swipe was up, down, left, or right
    string GetSwipeDirection(Vector2 swipeVector)
    {
        // Check if swipe was more horizontal or vertical
        if (Mathf.Abs(swipeVector.x) > Mathf.Abs(swipeVector.y))
        {
            // Horizontal swipe
            if (swipeVector.x > 0)
                return "Right";
            else
                return "Left";
        }
        else
        {
            // Vertical swipe
            if (swipeVector.y > 0)
                return "Up";
            else
                return "Down";
        }
    }

    // Determine if swipe was on left or right side of screen
    string GetHandSide(Vector2 screenPosition)
    {
        // If finger started on left half of screen, call it "Left Hand"
        if (screenPosition.x < Screen.width / 2)
            return "Left Hand";
        else
            return "Right Hand";
    }

    // Swipe flags - these stay active as long as finger is in position
    public bool LeftUP = false;
    public bool LeftDown = false;
    public bool RightUP = false;
    public bool RightDown = false;

    // Continuous swipe detection - keeps flags active
    public void OnSwipeDetectedContinuous(string handSide, string direction)
    {
        logger.Log($"CONTINUOUS SWIPE: {handSide} - {direction}");

        // Reset all flags for this hand first
        ResetFlagsForHand(handSide);

        // Set the appropriate flag based on current swipe
        if (handSide == "Left Hand")
        {
            if (direction == "Up")
            {
                LeftUP = true;
            }
            else if (direction == "Down")
            {
                LeftDown = true;
            }
        }
        else if (handSide == "Right Hand")
        {
            if (direction == "Up")
            {
                RightUP = true;
            }
            else if (direction == "Down")
            {
                RightDown = true;
            }
        }
    }

    // Check if swipe is currently active (don't reset flags)
    public bool IsSwipeActive(string name)
    {
        if (name == "LeftUP")
        {
            return LeftUP;
        }
        else if (name == "LeftDown")
        {
            return LeftDown;
        }
        else if (name == "RightUP")
        {
            return RightUP;
        }
        else if (name == "RightDown")
        {
            return RightDown;
        }

        return false;
    }

    // Get position of specific swipe type
    public Vector2 GetSwipePosition(string swipeType)
    {
        foreach (var kvp in fingerCurrentPositions)
        {
            int fingerIndex = kvp.Key;
            Vector2 position = kvp.Value;

            if (fingerHandSides.ContainsKey(fingerIndex) &&
                fingerCurrentDirections.ContainsKey(fingerIndex))
            {
                string handSide = fingerHandSides[fingerIndex];
                string direction = fingerCurrentDirections[fingerIndex];

                string currentSwipeType = handSide.Replace(" Hand", "") + direction;

                if (currentSwipeType == swipeType)
                {
                    return position;
                }
            }
        }
        return Vector2.zero;
    }

    // FIXED: Get Y-coordinate difference for rotation combinations (for landscape mode)
    public float GetRotationYDifference()
    {
        float yDifference = 0f;

        // Right rotation: LeftUP and RightDown
        if (IsSwipeActive("LeftUP") && IsSwipeActive("RightDown"))
        {
            Vector2 leftUpPos = GetSwipePosition("LeftUp");
            Vector2 rightDownPos = GetSwipePosition("RightDown");

            // Use Y coordinates for UP/DOWN swipes
            yDifference = leftUpPos.y - rightDownPos.y; // LeftUP should be higher than RightDown
            logger.Log($"RIGHT rotation - LeftUP Y({leftUpPos.y:F0}) RightDown Y({rightDownPos.y:F0}) = {yDifference:F0}");
            return yDifference;
        }
        // Left rotation: LeftDown and RightUP
        else if (IsSwipeActive("LeftDown") && IsSwipeActive("RightUP"))
        {
            Vector2 leftDownPos = GetSwipePosition("LeftDown");
            Vector2 rightUpPos = GetSwipePosition("RightUp");

            // Use Y coordinates for UP/DOWN swipes
            yDifference = rightUpPos.y - leftDownPos.y; // RightUP should be higher than LeftDown
            logger.Log($"LEFT rotation - RightUP Y({rightUpPos.y:F0}) LeftDown Y({leftDownPos.y:F0}) = {yDifference:F0}");
            return yDifference;
        }

        return 0f;
    }

    // Check which rotation combination is active
    public string GetActiveRotationCombination()
    {
        if (IsSwipeActive("LeftUP") && IsSwipeActive("RightDown"))
        {
            return "RIGHT";
        }
        else if (IsSwipeActive("LeftDown") && IsSwipeActive("RightUP"))
        {
            return "LEFT";
        }

        return "NONE";
    }
}
