
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CameraVisibilityOptimizer : MonoBehaviour
{
    [Header("Camera")]
    public Camera targetCamera;

    [Header("Objects to Optimize")]
    public GameObject[] targetObjects;

    [Header("Occlusion Settings")]
    public LayerMask occlusionLayers;
    public float checkInterval = 0.2f;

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

    IEnumerator CheckVisibility()
    {
        while (true)
        {
            if (targetCamera != null)
            {
                cameraPlanes = GeometryUtility.CalculateFrustumPlanes(targetCamera);

                foreach (ObjectData obj in objects)
                {
                    for (int i = 0; i < obj.renderers.Length; i++)
                    {
                        Renderer rend = obj.renderers[i];

                        if (rend == null) continue;
                        if (!obj.originalStates[i]) continue;

                        // 1. ตรวจสอบว่าอยู่ในมุมกล้องหรือไม่
                        bool inCameraView = GeometryUtility.TestPlanesAABB(
                            cameraPlanes,
                            rend.bounds
                        );

                        if (!inCameraView)
                        {
                            rend.enabled = false;
                            continue;
                        }

                        // 2. ตรวจสอบว่ามีสิ่งกีดขวางหรือไม่
                        bool isBlocked = IsOccluded(rend.bounds);

                        rend.enabled = !isBlocked;
                    }
                }
            }

            yield return new WaitForSeconds(checkInterval);
        }
    }

    bool IsOccluded(Bounds bounds)
    {
        Vector3 center = bounds.center;
        Vector3 extents = bounds.extents;

        Vector3[] points =
        {
            center,
            center + new Vector3(extents.x, 0, 0),
            center - new Vector3(extents.x, 0, 0),
            center + new Vector3(0, extents.y, 0),
            center - new Vector3(0, extents.y, 0)
        };

        foreach (Vector3 point in points)
        {
            Vector3 direction = point - targetCamera.transform.position;
            float distance = direction.magnitude;

            if (distance <= 0.01f) return false;

            bool hitWall = Physics.Raycast(
                targetCamera.transform.position,
                direction.normalized,
                distance,
                occlusionLayers,
                QueryTriggerInteraction.Ignore
            );

            // ถ้ามีจุดใดมองเห็นได้ แสดงวัตถุ
            if (!hitWall)
                return false;
        }

        // ทุกจุดถูกสิ่งกีดขวางบัง
        return true;
    }
}
