using UnityEngine;

public class GhostHealth : MonoBehaviour
{
    [Header("Health")]
    public int baseHealth = 1;
    private int currentHealth;
    public int scoreValue = 100;

    // ใช้ Awake แทน Start เพื่อไม่ให้เขียนทับค่า SetBonusHealth ที่เรียกหลัง Instantiate
    void Awake()
    {
        currentHealth = baseHealth;
    }

    public void SetBonusHealth(int bonus)
    {
        currentHealth = baseHealth + bonus;
        Debug.Log("Ghost HP = " + currentHealth);
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        ScoreManager scoreManager = FindFirstObjectByType<ScoreManager>();
        if (scoreManager != null)
        {
            scoreManager.AddScore(scoreValue);
        }

        if (StageManager.instance != null)
        {
            StageManager.instance.EnemyDied();
        }

        Destroy(gameObject);
    }
}