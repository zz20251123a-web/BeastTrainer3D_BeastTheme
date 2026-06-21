using UnityEngine;

public class BeastAttack : MonoBehaviour
{
    public Transform target;
    public float attackRange = 1.6f;
    public float attackDamage = 10f;
    public float attackCooldown = 1f;
    public float hitReward = 10f;
    public float defeatReward = 30f;

    private float cooldownTimer = 0f;
    private TrainingReward rewardSystem;

    void Start()
    {
        rewardSystem = GetComponent<TrainingReward>();
    }

    void Update()
    {
        if (target == null)
        {
            return;
        }

        BeastHealth targetHealth = target.GetComponent<BeastHealth>();

        if (targetHealth == null || targetHealth.isDead)
        {
            return;
        }

        cooldownTimer -= Time.deltaTime;

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance <= attackRange && cooldownTimer <= 0)
        {
            Attack(targetHealth);
            cooldownTimer = attackCooldown;
        }
    }

    void Attack(BeastHealth targetHealth)
    {
        if (targetHealth == null || targetHealth.isDead)
        {
            return;
        }

        targetHealth.TakeDamage(attackDamage);

        if (targetHealth.isDead)
        {
            Debug.Log(gameObject.name + " 击败了 " + target.name);

            if (rewardSystem != null)
            {
                rewardSystem.AddReward(defeatReward, "击败敌人");
            }

            return;
        }

        Debug.Log(gameObject.name + " 攻击了 " + target.name);

        if (rewardSystem != null)
        {
            rewardSystem.AddReward(hitReward, "攻击命中");
        }
    }
}