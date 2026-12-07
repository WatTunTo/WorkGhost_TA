using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class GhostAI : MonoBehaviour
{
    enum Sight { Clear, BlockedByWall, BlockedByGhost }

    [Header("References")]
    public Transform player;
    public GameObject projectilePrefab;
    public Transform shootPoint;          // ถ้าไม่ใส่ จะยิงจาก ตำแหน่งผี + eyeHeight
    public LineRenderer aimLine;          // (Optional) เส้นเล็ง แสดงตอนผีหยุดเล็ง

    [Header("Movement")]
    public float moveSpeed = 3.5f;
    public float turnSpeed = 6f;          // ความเร็วหันหาผู้เล่นตอนหยุดยิง
    public float repathInterval = 0.25f;  // ผีคิดใหม่ทุกกี่วินาที

    [Header("Shooting")]
    public float shootInterval = 5f;
    public float shootIntervalJitter = 1f; // สุ่ม +/- เพื่อไม่ให้ยิงพร้อมกัน
    public float firstShotDelay = 1f;      // หน่วงหลังหยุดเล็ง ก่อนยิงนัดแรก
    public float shootRange = 20f;         // ไกลสุดที่จะหยุดยิง

    [Header("Line of Sight")]
    public float eyeHeight = 1.5f;         // ความสูงจุดยิง (ถ้าไม่มี shootPoint)
    public float aimHeight = 1f;           // ความสูงจุดเล็งบนตัวผู้เล่น
    public float projectileRadius = 0.25f; // ความหนากระสุน กันเฉียดมุมกำแพง

    [Header("Spacing (กระจายตำแหน่งยิง)")]
    public float minShooterAngle = 25f;    // ผีที่ยิงอยู่ ต้องห่างกันอย่างน้อยกี่องศา (มองจากผู้เล่น)
    public float minOrbitRadius = 5f;

    [Header("Debug")]
    public bool drawDebug = true;          // เขียว=ยิงได้ แดง=ติดกำแพง เหลือง=ติดผี

    static readonly List<GhostAI> allGhosts = new List<GhostAI>();
    static readonly RaycastHit[] hitBuffer = new RaycastHit[16];

    private NavMeshAgent agent;
    private float shootTimer;
    private float repathTimer;
    private bool isHolding; // true = หยุดเล็ง/ยิงอยู่

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = 0f;
        agent.avoidancePriority = Random.Range(30, 70); // ให้ผีหลบกันเอง
    }

    void OnEnable()  { allGhosts.Add(this); }
    void OnDisable() { allGhosts.Remove(this); }

    void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        shootTimer = NextInterval();
        repathTimer = Random.Range(0f, repathInterval); // สลับเวลาคิด ไม่ให้ทุกตัวคิดพร้อมกัน
        if (aimLine != null) aimLine.enabled = false;
    }

    void Update()
    {
        if (player == null) return;

        // คิดใหม่เป็นช่วงๆ (ประหยัดกว่าคิดทุกเฟรม)
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f)
        {
            repathTimer = repathInterval + Random.Range(0f, 0.1f);
            Think();
        }

        if (isHolding)
        {
            FaceTarget();

            if (aimLine != null)
            {
                aimLine.SetPosition(0, GetEye());
                aimLine.SetPosition(1, GetAimPoint());
            }

            shootTimer -= Time.deltaTime;
            if (shootTimer <= 0f) TryShoot();
        }
    }

    // ---------------- ตัดสินใจ ----------------
    void Think()
    {
        if (!agent.isOnNavMesh) return;

        Vector3 eye = GetEye();
        Vector3 aim = GetAimPoint();

        Sight sight = CheckSight(eye, aim, out GhostAI blocker);
        bool inRange = Flat(player.position - transform.position).magnitude <= shootRange;
        GhostAI crowder = FindCrowdingShooter();

        if (drawDebug)
        {
            Color c = sight == Sight.Clear ? Color.green :
                      sight == Sight.BlockedByWall ? Color.red : Color.yellow;
            Debug.DrawLine(eye, aim, c, repathInterval + 0.1f);
        }

        // 1) เห็นผู้เล่นชัด + อยู่ในระยะ + ไม่ซ้อนกับผีที่ยิงอยู่ -> หยุดเล็ง
        if (sight == Sight.Clear && inRange && crowder == null)
        {
            SetHolding(true);
            return;
        }

        SetHolding(false);

        // 2) ถูกผีตัวอื่นบัง -> เดินอ้อมไปอีกมุม
        if (sight == Sight.BlockedByGhost && blocker != null)
        {
            OrbitAround(blocker);
        }
        // 3) เห็นผู้เล่นแต่มีผียืนยิงอยู่แล้วมุมใกล้กัน -> เดินไปมุมที่ห่างกว่า
        else if (sight == Sight.Clear && inRange && crowder != null)
        {
            OrbitAround(crowder);
        }
        // 4) ติดกำแพง / ไกลเกินไป -> เดินตามผู้เล่น (NavMesh จะพาอ้อมกำแพงให้เอง)
        else
        {
            agent.SetDestination(player.position);
        }
    }

    void SetHolding(bool hold)
    {
        if (isHolding == hold) return;
        isHolding = hold;

        if (agent.isOnNavMesh)
        {
            agent.isStopped = hold;
            if (hold) agent.velocity = Vector3.zero;
        }

        if (hold && shootTimer < firstShotDelay) shootTimer = firstShotDelay;
        if (aimLine != null) aimLine.enabled = hold;
    }

    // ---------------- เช็คเส้นสายตา ----------------
    // ยิง SphereCast จากจุดยิงไปหาผู้เล่น แล้วดูว่าสิ่งแรกที่เจอคืออะไร
    Sight CheckSight(Vector3 from, Vector3 to, out GhostAI blocker)
    {
        blocker = null;

        Vector3 dir = to - from;
        float dist = dir.magnitude;
        if (dist < 0.01f) return Sight.Clear;
        dir /= dist;

        int count = Physics.SphereCastNonAlloc(from, projectileRadius, dir, hitBuffer,
                                               dist, ~0, QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        Sight result = Sight.Clear;

        for (int i = 0; i < count; i++)
        {
            Collider col = hitBuffer[i].collider;

            if (col.transform.IsChildOf(transform)) continue;            // ตัวเอง
            if (col.GetComponentInParent<Projectile>() != null) continue; // กระสุน
            if (hitBuffer[i].distance >= nearest) continue;              // เอาแค่ตัวที่ใกล้สุด

            nearest = hitBuffer[i].distance;

            if (col.GetComponentInParent<PlayerHealth>() != null)
            {
                result = Sight.Clear;
                blocker = null;
            }
            else
            {
                GhostAI g = col.GetComponentInParent<GhostAI>();
                if (g != null) { result = Sight.BlockedByGhost; blocker = g; }
                else           { result = Sight.BlockedByWall;  blocker = null; }
            }
        }

        return result;
    }

    // ผีตัวอื่นที่หยุดยิงอยู่ และมุมจากผู้เล่นใกล้เราเกินไป
    GhostAI FindCrowdingShooter()
    {
        Vector3 myDir = Flat(transform.position - player.position);

        foreach (GhostAI g in allGhosts)
        {
            if (g == this || !g.isHolding) continue;

            Vector3 otherDir = Flat(g.transform.position - player.position);
            if (Vector3.Angle(myDir, otherDir) < minShooterAngle) return g;
        }
        return null;
    }

    // เดินวนรอบผู้เล่น ไปยังมุมที่ห่างจากผีตัว other พอ
    void OrbitAround(GhostAI other)
    {
        Vector3 center = player.position;
        Vector3 a = Flat(other.transform.position - center);
        Vector3 b = Flat(transform.position - center);

        if (b.sqrMagnitude < 0.01f)
        {
            agent.SetDestination(center);
            return;
        }

        float radius = Mathf.Clamp(b.magnitude, minOrbitRadius, shootRange * 0.9f);
        float sign = Vector3.SignedAngle(a, b, Vector3.up) >= 0f ? 1f : -1f;

        Vector3 target = center +
            Quaternion.AngleAxis(sign * minShooterAngle * 1.5f, Vector3.up) * b.normalized * radius;

        if (NavMesh.SamplePosition(target, out NavMeshHit navHit, 4f, NavMesh.AllAreas))
            agent.SetDestination(navHit.position);
        else
            agent.SetDestination(center);
    }

    // ---------------- ยิง ----------------
    void TryShoot()
    {
        Vector3 eye = GetEye();
        Vector3 aim = GetAimPoint();

        // เช็คอีกรอบก่อนยิงจริง เผื่อมีอะไรมาบังพอดี
        if (CheckSight(eye, aim, out _) != Sight.Clear)
        {
            SetHolding(false);
            shootTimer = 0.3f;
            repathTimer = 0f; // ให้คิดใหม่ทันที
            return;
        }

        Fire(eye, aim);
        shootTimer = NextInterval();
    }

    void Fire(Vector3 spawnPos, Vector3 aim)
    {
        if (projectilePrefab == null) return;

        GameObject proj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        Vector3 direction = (aim - spawnPos).normalized;

        Projectile projectileScript = proj.GetComponent<Projectile>();
        if (projectileScript != null)
            projectileScript.SetDirection(direction);
    }

    // ---------------- ตัวช่วย ----------------
    Vector3 GetEye()
    {
        return shootPoint != null ? shootPoint.position
                                  : transform.position + Vector3.up * eyeHeight;
    }

    Vector3 GetAimPoint()
    {
        return player.position + Vector3.up * aimHeight;
    }

    float NextInterval()
    {
        return Mathf.Max(0.5f, shootInterval + Random.Range(-shootIntervalJitter, shootIntervalJitter));
    }

    void FaceTarget()
    {
        Vector3 d = Flat(player.position - transform.position);
        if (d.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(d), Time.deltaTime * turnSpeed);
        }
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, shootRange);
    }
}