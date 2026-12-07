using UnityEngine;

public class Projectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    public float speed = 10f;
    public int damage = 1;
    public float lifetime = 5f; // ทำลายตัวเองหลัง 5 วิ

    private Vector3 direction;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void Update()
    {
        float moveDistance = speed * Time.deltaTime;
        bool reflected = gameObject.CompareTag("ReflectedProjectile");

        // ยิง Ray ล่วงหน้า (ไม่สนใจ Trigger) เพื่อกันกระสุนทะลุกำแพง
        if (Physics.Raycast(transform.position, direction, out RaycastHit hit,
                            moveDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            Collider col = hit.collider;

            if (col.GetComponentInParent<Projectile>() == null)
            {
                GhostHealth ghostHealth = col.GetComponentInParent<GhostHealth>();
                bool hitPlayer = col.GetComponentInParent<PlayerHealth>() != null;

                if (ghostHealth != null)
                {
                    // เฉพาะกระสุนที่สะท้อนแล้วเท่านั้นที่ทำร้ายผี กระสุนปกติผ่านตัวผีไป
                    if (reflected)
                    {
                        ghostHealth.TakeDamage(damage);
                        Destroy(gameObject);
                        return;
                    }
                }
                else if (!hitPlayer)
                {
                    // ไม่ใช่ผี ไม่ใช่ผู้เล่น = กำแพง/สิ่งกีดขวาง
                    Destroy(gameObject);
                    return;
                }
                // โดนผู้เล่น: ปล่อยให้ OnTriggerEnter จัดการ (เพื่อให้ Parry ทำงานก่อน)
            }
        }

        transform.position += direction * moveDistance;
    }

    public void SetDirection(Vector3 dir)
    {
        direction = dir.normalized;

        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (gameObject.tag == "ReflectedProjectile")
        {
            if (other.CompareTag("Ghost"))
            {
                GhostHealth ghostHealth = other.GetComponentInParent<GhostHealth>();
                if (ghostHealth != null)
                {
                    ghostHealth.TakeDamage(damage);
                }
                Destroy(gameObject);
            }

            if (other.CompareTag("Wall"))
            {
                Destroy(gameObject);
            }
        }
        else
        {
            if (other.CompareTag("Player"))
            {
                PlayerHealth playerHealth = other.GetComponent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(damage);
                }
                Destroy(gameObject);
            }

            if (other.CompareTag("Wall"))
            {
                Destroy(gameObject);
            }
        }
    }
}