
using UnityEngine;
using Unity.Profiling;
using System.Collections.Generic;

public class PerformanceStats : MonoBehaviour
{
    [Header("Display")]
    public bool showStats = true;
    public KeyCode toggleKey = KeyCode.F3;

    [Header("Position")]
    public Vector2 windowPosition = new Vector2(10, 10);
    public float windowWidth = 300f;

    private float frameTime;
    private float fps;

    private ProfilerRecorder mainThreadRecorder;
    private ProfilerRecorder renderThreadRecorder;
    private ProfilerRecorder gpuRecorder;
    private ProfilerRecorder batchesRecorder;
    private ProfilerRecorder setPassRecorder;
    private ProfilerRecorder drawCallsRecorder;
    

    void OnEnable()
    {
        FrameTimingManager.CaptureFrameTimings();
        
        mainThreadRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Internal, "Main Thread");

        renderThreadRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render, "CPU Render Thread Frame Time");

        gpuRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render, "GPU Frame Time");

        batchesRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render, "Batches Count");

        setPassRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render, "SetPass Calls Count");

        drawCallsRecorder = ProfilerRecorder.StartNew(
            ProfilerCategory.Render, "Draw Calls Count");
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            showStats = !showStats;

        float currentFrameTime = Time.unscaledDeltaTime * 1000f;

        frameTime = Mathf.Lerp(
            frameTime,
            currentFrameTime,
            0.1f
        );

        fps = frameTime > 0 ? 1000f / frameTime : 0;
    }

    void OnGUI()
    {
        if (!showStats) return;

        float width = windowWidth;
        float height = 210f;


        GUI.Box(
            new Rect(windowPosition.x, windowPosition.y, width, height),
            ""
        );

        GUILayout.BeginArea(new Rect(
            windowPosition.x + 10,
            windowPosition.y + 8,
            width - 20,
            height - 15
        ));

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 16;
        style.normal.textColor = Color.white;

        GUILayout.Label(
            $"Frame     {frameTime:F2} ms  ({fps:F0} FPS)", style);

        GUILayout.Label(
            $"Main      {GetTime(mainThreadRecorder)}", style);

        GUILayout.Label(
            $"Render    {GetTime(renderThreadRecorder)}", style);

        GUILayout.Label(
            $"GPU       {GetTime(gpuRecorder)}", style);

        GUILayout.Space(3);

        GUILayout.Label(
            $"Batches   {GetValue(batchesRecorder)}    " +
            $"SetPass {GetValue(setPassRecorder)}", style);

        GUILayout.Label(
            $"Draw calls {GetValue(drawCallsRecorder)}", style);

        float renderScale = Mathf.Sqrt(
            ScalableBufferManager.widthScaleFactor *
            ScalableBufferManager.heightScaleFactor
        );

        GUILayout.Label(
            $"Render scale {renderScale:F2}   vSync {QualitySettings.vSyncCount}",
            style
        );
        
        
        
        GUILayout.EndArea();
    }

    string GetTime(ProfilerRecorder recorder)
    {
        if (!recorder.Valid) return "N/A";

        return $"{recorder.LastValue / 1000000f:F2} ms";
    }

    string GetValue(ProfilerRecorder recorder)
    {
        if (!recorder.Valid) return "N/A";

        return recorder.LastValue.ToString();
    }

    void OnDisable()
    {
        mainThreadRecorder.Dispose();
        renderThreadRecorder.Dispose();
        gpuRecorder.Dispose();
        batchesRecorder.Dispose();
        setPassRecorder.Dispose();
        drawCallsRecorder.Dispose();
    }
}