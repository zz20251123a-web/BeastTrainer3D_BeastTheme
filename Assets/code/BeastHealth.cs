using UnityEngine;

public class BeastHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float currentHealth = 100f;
    public bool isDead = false;
    public bool showHealthLog = false;

    void Start()
    {
        ResetHealth();
    }

    public void TakeDamage(float damage)
    {
        if (isDead)
        {
            return;
        }

        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            currentHealth = 0;
            isDead = true;

            if (showHealthLog)
            {
                Debug.Log(gameObject.name + " 已经倒下");
            }
        }
        else
        {
            if (showHealthLog)
            {
                Debug.Log(gameObject.name + " 当前血量：" + currentHealth);
            }
        }
    }

    public void ResetHealth()
    {
        currentHealth = maxHealth;
        isDead = false;
    }
}