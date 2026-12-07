
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CameraVisibilityOptimizer : MonoBehaviour
{
    [Header("Camera")]
    public Camera targetCamera;

    [Header("Objects to Optimize")]
    public GameObject[] targetObjects;

    [Header("Settings")]
    public float checkInterval = 0.2f;

    [Header("System Toggle")]
    public KeyCode toggleKey = KeyCode.F2;
    public bool optimizationEnabled = true;

    private Plane[] cameraPlanes;

    private class ObjectData
    {
        public Renderer[] renderers;
        public bool[] originalStates;
    }

    private List<ObjectData> objects = new List<ObjectData>();

    void Start()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        foreach (GameObject obj in targetObjects)
        {
            if (obj == null) continue;

            ObjectData data = new ObjectData();

            data.renderers = obj.GetComponentsInChildren<Renderer>(true);
            data.originalStates = new bool[data.renderers.Length];

            for (int i = 0; i < data.renderers.Length; i++)
            {
                if (data.renderers[i] != null)
                    data.originalStates[i] = data.renderers[i].enabled;
            }

            objects.Add(data);
        }

        StartCoroutine(CheckVisibility());
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            optimizationEnabled = !optimizationEnabled;

            if (!optimizationEnabled)
            {
                RestoreAllRenderers();
                Debug.Log("Camera Optimization: OFF");
            }
            else
            {
                Debug.Log("Camera Optimization: ON");
            }
        }
    }

    IEnumerator CheckVisibility()
    {
        while (true)
        {
            if (optimizationEnabled && targetCamera != null)
            {
                cameraPlanes = GeometryUtility.CalculateFrustumPlanes(targetCamera);

                foreach (ObjectData obj in objects)
                {
                    for (int i = 0; i < obj.renderers.Length; i++)
                    {
                        Renderer rend = obj.renderers[i];

                        if (rend == null) continue;
                        if (!obj.originalStates[i]) continue;

                        bool isVisible = GeometryUtility.TestPlanesAABB(
                            cameraPlanes,
                            rend.bounds
                        );

                        rend.enabled = isVisible;
                    }
                }
            }

            yield return new WaitForSeconds(checkInterval);
        }
    }

    void RestoreAllRenderers()
    {
        foreach (ObjectData obj in objects)
        {
            for (int i = 0; i < obj.renderers.Length; i++)
            {
                if (obj.renderers[i] == null) continue;

                obj.renderers[i].enabled = obj.originalStates[i];
            }
        }
    }
}
