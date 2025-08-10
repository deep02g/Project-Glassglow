using UnityEngine;

public class Logger : MonoBehaviour
{
    [Header("Simple Logger Settings")]
    [SerializeField] private bool enableLogging = true;
    [SerializeField] private string logPrefix = "LOG";
    [SerializeField] private Color logColor = Color.white;

    public void Log(object message)
    {
        if (!enableLogging) return;

        string colorHex = ColorUtility.ToHtmlStringRGB(logColor);
        string formattedMessage = $"<color=#{colorHex}>[{logPrefix}] {message}</color>";

        Debug.Log(formattedMessage);
    }
}
