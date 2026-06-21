using UnityEngine;

public enum EnemyBeastPersonality
{
    Brute,
    Skirmisher,
    Hunter
}

public class EnemyBeastBrain : MonoBehaviour
{
    public Transform target;
    public EnemyBeastPersonality personality = EnemyBeastPersonality.Brute;

    public float moveSpeed = 1.8f;
    public float strafeSpeed = 1.6f;
    public float attackRange = 1.6f;
    public float safeDistance = 3f;
    public float attackDamage = 8f;
    public float attackCooldown = 1.2f;
    public float decisionInterval = 1f;
    public float hitPunishment = -2f;
    public bool showEnemyLog = false;

    public float approachWeight = 4f;
    public float attackWeight = 4f;
    public float retreatWeight = 1f;
    public float idleWeight = 1f;
    public float strafeWeight = 1f;

    private float decisionTimer = 0f;
    private float attackCooldownTimer = 0f;
    private int strafeDirection = -1;
    private string currentAction = "Idle";

    void Start()
    {
        ApplyPersonality();
    }

    void Update()
    {
        if (target == null)
        {
            return;
        }

        BeastHealth selfHealth = GetComponent<BeastHealth>();
        if (selfHealth != null && selfHealth.isDead)
        {
            currentAction = "Idle";
            return;
        }

        BeastHealth targetHealth = target.GetComponent<BeastHealth>();
        if (targetHealth == null || targetHealth.isDead)
        {
            currentAction = "Idle";
            return;
        }

        attackCooldownTimer -= Time.deltaTime;
        decisionTimer -= Time.deltaTime;

        if (decisionTimer <= 0)
        {
            ChooseAction();
            decisionTimer = decisionInterval;
        }

        ExecuteCurrentAction();
    }

    void ApplyPersonality()
    {
        if (personality == EnemyBeastPersonality.Brute)
        {
            approachWeight = 5f;
            attackWeight = 5f;
            retreatWeight = 0.5f;
            idleWeight = 0.8f;
            strafeWeight = 0.6f;

            moveSpeed = 1.8f;
            strafeSpeed = 1.4f;
            attackDamage = 8f;
            attackCooldown = 1.2f;
        }
        else if (personality == EnemyBeastPersonality.Skirmisher)
        {
            approachWeight = 4f;
            attackWeight = 3f;
            retreatWeight = 3.5f;
            idleWeight = 1.2f;
            strafeWeight = 3f;

            moveSpeed = 2.1f;
            strafeSpeed = 2f;
            attackDamage = 6f;
            attackCooldown = 1.4f;
        }
        else if (personality == EnemyBeastPersonality.Hunter)
        {
            approachWeight = 3f;
            attackWeight = 4.5f;
            retreatWeight = 1.5f;
            idleWeight = 3f;
            strafeWeight = 2.5f;

            moveSpeed = 1.7f;
            strafeSpeed = 1.8f;
            attackDamage = 9f;
            attackCooldown = 1.6f;
        }

        if (showEnemyLog)
        {
            Debug.Log(gameObject.name + " 敌猫性格初始化：" + personality);
        }
    }

    void ChooseAction()
    {
        float distance = Vector3.Distance(transform.position, target.position);

        float approachScore = approachWeight + Random.Range(-1f, 1f);
        float attackScore = attackWeight + Random.Range(-1f, 1f);
        float retreatScore = retreatWeight + Random.Range(-1f, 1f);
        float idleScore = idleWeight + Random.Range(-0.5f, 0.8f);
        float strafeScore = strafeWeight + Random.Range(-1f, 1f);

        if (distance <= attackRange)
        {
            attackScore += 2f;
            strafeScore += 1f;

            if (personality == EnemyBeastPersonality.Skirmisher)
            {
                retreatScore += 1.5f;
                strafeScore += 1f;
            }

            if (personality == EnemyBeastPersonality.Hunter)
            {
                idleScore += 0.8f;
                strafeScore += 1f;
            }
        }
        else if (distance <= safeDistance)
        {
            approachScore += 0.5f;
            attackScore -= 0.5f;
            strafeScore += 1.5f;
        }
        else
        {
            approachScore += 2f;
            attackScore -= 1f;
            retreatScore -= 2f;
            strafeScore -= 1f;
        }

        approachScore = Mathf.Max(0.1f, approachScore);
        attackScore = Mathf.Max(0.1f, attackScore);
        retreatScore = Mathf.Max(0.1f, retreatScore);
        idleScore = Mathf.Max(0.1f, idleScore);
        strafeScore = Mathf.Max(0.1f, strafeScore);

        float totalScore = approachScore + attackScore + retreatScore + idleScore + strafeScore;
        float randomValue = Random.Range(0, totalScore);

        if (randomValue < approachScore)
        {
            currentAction = "Approach";
        }
        else if (randomValue < approachScore + attackScore)
        {
            currentAction = "Attack";
            Attack();
        }
        else if (randomValue < approachScore + attackScore + retreatScore)
        {
            currentAction = "Retreat";
        }
        else if (randomValue < approachScore + attackScore + retreatScore + strafeScore)
        {
            currentAction = "Strafe";

            if (Random.value < 0.3f)
            {
                strafeDirection *= -1;
            }
        }
        else
        {
            currentAction = "Idle";
        }
    }

    void ExecuteCurrentAction()
    {
        if (currentAction == "Approach")
        {
            MoveTowardTarget();
        }
        else if (currentAction == "Retreat")
        {
            MoveAwayFromTarget();
        }
        else if (currentAction == "Strafe")
        {
            StrafeAroundTarget();
        }
    }

    void MoveTowardTarget()
    {
        float distance = Vector3.Distance(transform.position, target.position);

        if (distance <= attackRange)
        {
            return;
        }

        Vector3 direction = target.position - transform.position;
        direction.y = 0;
        direction.Normalize();

        transform.position += direction * moveSpeed * Time.deltaTime;
        transform.forward = direction;
    }

    void MoveAwayFromTarget()
    {
        float distance = Vector3.Distance(transform.position, target.position);

        if (distance >= safeDistance)
        {
            currentAction = "Idle";
            return;
        }

        Vector3 direction = transform.position - target.position;
        direction.y = 0;
        direction.Normalize();

        transform.position += direction * moveSpeed * Time.deltaTime;
        transform.forward = -direction;
    }

    void StrafeAroundTarget()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0;

        if (toTarget.sqrMagnitude < 0.01f)
        {
            return;
        }

        Vector3 forward = toTarget.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward) * strafeDirection;

        transform.position += side * strafeSpeed * Time.deltaTime;
        transform.forward = forward;
    }

    void Attack()
    {
        if (attackCooldownTimer > 0)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance > attackRange)
        {
            currentAction = "Approach";
            return;
        }

        BeastHealth targetHealth = target.GetComponent<BeastHealth>();

        if (targetHealth == null || targetHealth.isDead)
        {
            return;
        }

        targetHealth.TakeDamage(attackDamage);
        attackCooldownTimer = attackCooldown;

        if (showEnemyLog)
        {
            Debug.Log(gameObject.name + " 攻击了 " + target.name);
        }

        BeastBrain targetBrain = target.GetComponent<BeastBrain>();
        if (targetBrain != null && !targetHealth.isDead)
        {
            targetBrain.ReceivePunishment(hitPunishment, "被敌人击中");
        }
    }

    public void RestartBattle()
    {
        decisionTimer = 0f;
        attackCooldownTimer = 0f;
        strafeDirection = -1;
        currentAction = "Idle";
    }
}