using UnityEngine;

// วางบน Cube ที่ติ๊ก Is Trigger ไว้ตรงทางเข้าโซนของด่านถัดไป
[RequireComponent(typeof(Collider))]
public class StageTrigger : MonoBehaviour
{
    [Tooltip("ลำดับด่านที่จะเริ่มเมื่อผู้เล่นเดินเข้ามา (0 = ด่าน 1, 1 = ด่าน 2, 2 = ด่าน 3)")]
    public int stageIndex = 1;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;

        if (StageManager.instance != null)
            StageManager.instance.TryStartStage(stageIndex);
    }
}