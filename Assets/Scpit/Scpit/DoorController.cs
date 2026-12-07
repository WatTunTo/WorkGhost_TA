using System.Collections;
using UnityEngine;

// วางสคริปต์นี้บน "Pivot" (Empty GameObject ที่อยู่ตรงมุมบานพับ)
// ส่วนแผ่นประตู (Cube) ให้เป็นลูกของ Pivot แล้วเลื่อนออกไปครึ่งความกว้าง
public class DoorController : MonoBehaviour
{
    [Header("Door Settings")]
    public float openAngle = -90f;   // องศาที่หมุนรอบแกน Y (ถ้าเปิดผิดทาง ให้สลับบวก/ลบ)
    public float openDuration = 1.5f;
    public bool smooth = true;

    [Header("Cinematic")]
    public Camera cinematicCamera;   // กล้องที่ตัดไปดูตอนประตูเปิด

    private Quaternion closedRotation;
    private bool isOpen = false;

    void Awake()
    {
        closedRotation = transform.localRotation;

        if (cinematicCamera != null)
            cinematicCamera.gameObject.SetActive(false);
    }

    public IEnumerator Open()
    {
        if (isOpen) yield break;
        isOpen = true;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, openDuration);
            float k = smooth ? Mathf.SmoothStep(0f, 1f, t) : Mathf.Clamp01(t);
            transform.localRotation = closedRotation * Quaternion.Euler(0f, openAngle * k, 0f);
            yield return null;
        }

        transform.localRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
    }

    // สำหรับทดสอบ: ตอนกด Play คลิกขวาที่หัว Component แล้วเลือก "Test Open Door"
    [ContextMenu("Test Open Door")]
    void TestOpen()
    {
        StartCoroutine(Open());
    }
}