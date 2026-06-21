using UnityEngine;

public class EnemyCounterAttack : MonoBehaviour
{
    public Transform target;
    public float attackRange = 1.8f;
    public float attackDamage = 3f;
    public float attackCooldown = 1.5f;
    public float hitPunishment = -2f;

    private float cooldownTimer = 0f;

    void Update()
    {
        if (target == null)
        {
            return;
        }

        BeastBrain targetBrain = target.GetComponent<BeastBrain>();
        if (targetBrain != null && targetBrain.IsTrainingEnded)
        {
            return;
        }

        BeastHealth selfHealth = GetComponent<BeastHealth>();
        if (selfHealth != null && selfHealth.isDead)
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
            CounterAttack(targetHealth, targetBrain);
            cooldownTimer = attackCooldown;
        }
    }

    void CounterAttack(BeastHealth targetHealth, BeastBrain targetBrain)
    {
        if (targetHealth == null || targetHealth.isDead)
        {
            return;
        }

        if (targetBrain != null && targetBrain.IsTrainingEnded)
        {
            return;
        }

        targetHealth.TakeDamage(attackDamage);

        if (targetHealth.isDead)
        {
            Debug.Log(target.name + " 已被反击击倒");
            return;
        }

        Debug.Log(gameObject.name + " 反击了 " + target.name);

        if (targetBrain != null)
        {
            targetBrain.ReceivePunishment(hitPunishment, "被敌人击中");
        }
    }
}