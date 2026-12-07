using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 3;
    private int currentHealth;

    [Header("UI")]
    public Image[] heartImages; // ลาก Heart UI Image 3 อันเข้ามา
    public Sprite fullHeart;
    public Sprite emptyHeart;

    [Header("Game Over (ใช้เมื่อไม่มี StageManager เท่านั้น)")]
    public GameObject gameOverPanel;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0) return; // ตายแล้ว ไม่รับดาเมจซ้ำ

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0);

        UpdateHealthUI();

        Debug.Log("Player Hit! Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // เติมเลือดเต็ม (StageManager เรียกตอนเริ่มด่านใหม่หลังตาย)
    public void ResetHealth()
    {
        currentHealth = maxHealth;
        UpdateHealthUI();
    }

    void UpdateHealthUI()
    {
        for (int i = 0; i < heartImages.Length; i++)
        {
            if (i < currentHealth)
            {
                heartImages[i].sprite = fullHeart;
            }
            else
            {
                heartImages[i].sprite = emptyHeart;
            }
        }
    }

    void Die()
    {
        Debug.Log("Player Died!");

        // ระบบด่าน/โอกาส จัดการต่อ
        if (StageManager.instance != null)
        {
            StageManager.instance.OnPlayerDied();
            return;
        }

        // กรณีไม่มี StageManager ใช้แบบเดิม
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }
}