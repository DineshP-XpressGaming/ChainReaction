using System.Collections.Generic;
using UnityEngine;

public class DebugLogger : MonoBehaviour
{
    public static DebugLogger Instance;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Logs a message using a Unity Color and font size.
    /// </summary>
    public void Log(string message, Color color, int fontSize = 14)
    {
        string hexColor = ColorUtility.ToHtmlStringRGB(color);
        string formatted = $"<color=#{hexColor}><size={fontSize}>{message}</size></color>";
        Debug.Log(formatted);
    }

    /// <summary>
    /// Logs a message using a hex color string and font size.
    /// </summary>
    public void Log(string message, string hexColor = "#FFFFFF", int fontSize = 14)
    {
        string formatted = $"<color={hexColor}><size={fontSize}>{message}</size></color>";
        Debug.Log(formatted);
    }

    /// <summary>
    /// Logs a list of items using Unity Color.
    /// </summary>
    public void LogList<T>(List<T> list, Color color, int fontSize = 14)
    {
        string joined = string.Join(", ", list);
        Log($"List: [{joined}]", color, fontSize);
    }

    /// <summary>
    /// Logs a list of items using hex color.
    /// </summary>
    public void LogList<T>(List<T> list, string hexColor = "#00FF00", int fontSize = 14)
    {
        string joined = string.Join(", ", list);
        Log($"List: [{joined}]", hexColor, fontSize);
    }

    /// <summary>
    /// Logs a key-value pair using Unity Color.
    /// </summary>
    public void LogKV(string key, object value, Color color, int fontSize = 14)
    {
        Log($"{key}: {value}", color, fontSize);
    }

    /// <summary>
    /// Logs a key-value pair using hex color.
    /// </summary>
    public void LogKV(string key, object value, string hexColor = "#FFFFFF", int fontSize = 14)
    {
        Log($"{key}: {value}", hexColor, fontSize);
    }
}
