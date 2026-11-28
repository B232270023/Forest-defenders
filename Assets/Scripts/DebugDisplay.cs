using UnityEngine;
using System.Collections.Generic;

public class DebugDisplay : MonoBehaviour
{
    private List<string> debugMessages = new List<string>();
    private const int maxMessages = 5;
    private float messageDisplayTime = 3f;
    private Dictionary<string, float> messageTimers = new Dictionary<string, float>();

    private void OnEnable()
    {
        Application.logMessageReceived += LogCallback;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= LogCallback;
    }

    private void LogCallback(string condition, string stackTrace, LogType type)
    {
        if (type == LogType.Log || type == LogType.Warning)
        {
            string message = "[" + type.ToString() + "] " + condition;
            
            if (debugMessages.Count >= maxMessages)
            {
                debugMessages.RemoveAt(0);
            }
            
            debugMessages.Add(message);
            messageTimers[message] = Time.time + messageDisplayTime;
        }
    }

    private void Update()
    {
        // Remove old messages
        List<string> toRemove = new List<string>();
        foreach (var kvp in messageTimers)
        {
            if (Time.time > kvp.Value)
            {
                toRemove.Add(kvp.Key);
            }
        }
        
        foreach (var msg in toRemove)
        {
            debugMessages.Remove(msg);
            messageTimers.Remove(msg);
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 600, 200));
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 16;
        style.normal.textColor = Color.white;
        
        foreach (var message in debugMessages)
        {
            GUILayout.Label(message, style);
        }
        
        GUILayout.EndArea();
    }
}
