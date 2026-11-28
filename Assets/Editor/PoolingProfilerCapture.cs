#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Unity.Profiling;
using System;
using System.IO;

internal static class PoolingProfilerCapture
{
    private static EditorApplication.CallbackFunction updateCallback;
    private static ProfilerRecorder gcRecorder;
    private static ProfilerRecorder mainThreadRecorder;
    private static double startTime;
    private static double fpsTotal;
    private static int fpsSamples;
    private static int lastFrame = -1;
    private static long gcTotal;
    private static long gcMax;
    private static long mainTotal;
    private static long mainMax;
    private static long drawTotal;
    private static int samples;
    private static string captureLabel;
    private static string outputPath;

    public static void StartCapture(string label, double seconds = 8.0)
    {
        StopCapture("restarted");
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("Pooling profiler capture needs Play Mode.");
            return;
        }

        captureLabel = label;
        outputPath = Path.Combine(Application.temporaryCachePath, "TowerDefensePoolProfile_" + label + ".txt");
        gcRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 256);
        mainThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 256);
        startTime = EditorApplication.timeSinceStartup;
        fpsTotal = 0;
        fpsSamples = 0;
        lastFrame = -1;
        gcTotal = gcMax = mainTotal = mainMax = drawTotal = 0;
        samples = 0;
        updateCallback = () => Sample(seconds);
        EditorApplication.update += updateCallback;
        Debug.Log("Pooling profiler capture started: " + label + " for " + seconds + " seconds.");
    }

    private static void Sample(double seconds)
    {
        if (!EditorApplication.isPlaying)
        {
            StopCapture("Play Mode ended");
            return;
        }

        double elapsed = EditorApplication.timeSinceStartup - startTime;
        if (Time.frameCount != lastFrame)
        {
            lastFrame = Time.frameCount;
            float delta = Time.unscaledDeltaTime;
            if (delta > 0f && elapsed >= 0.5)
            {
                fpsTotal += 1.0 / delta;
                fpsSamples++;
            }
            if (elapsed >= 0.5)
            {
                long gc = gcRecorder.Valid ? gcRecorder.LastValue : 0;
                long main = mainThreadRecorder.Valid ? mainThreadRecorder.LastValue : 0;
                gcTotal += gc;
                if (gc > gcMax) gcMax = gc;
                mainTotal += main;
                if (main > mainMax) mainMax = main;
                drawTotal += UnityStats.drawCalls;
                samples++;
            }
        }

        if (elapsed >= seconds)
            StopCapture("completed");
    }

    public static void StopCapture(string reason = "stopped")
    {
        if (updateCallback != null)
        {
            EditorApplication.update -= updateCallback;
            updateCallback = null;
        }
        if (!gcRecorder.Valid && !mainThreadRecorder.Valid)
            return;

        double divisor = Math.Max(1, samples);
        string report = "POOL PROFILE " + captureLabel + " " + reason
            + " | fps(avg)=" + (fpsTotal / Math.Max(1, fpsSamples)).ToString("F1")
            + " | GC/frame avg=" + (gcTotal / divisor).ToString("F0") + "B max=" + gcMax + "B"
            + " | Main Thread avg=" + (mainTotal / divisor / 1000000.0).ToString("F3") + "ms max=" + (mainMax / 1000000.0).ToString("F3") + "ms"
            + " | Draw Calls avg=" + (drawTotal / divisor).ToString("F1")
            + " | samples=" + samples
            + " | valid=" + gcRecorder.Valid + "," + mainThreadRecorder.Valid;
        File.WriteAllText(outputPath, report);
        gcRecorder.Dispose();
        mainThreadRecorder.Dispose();
        gcRecorder = default;
        mainThreadRecorder = default;
        Debug.Log(report);
    }

    [MenuItem("Tools/Tower Defense/Capture performance for 8 seconds")]
    private static void StartManualCapture()
    {
        StartCapture("manual");
    }
}
#endif