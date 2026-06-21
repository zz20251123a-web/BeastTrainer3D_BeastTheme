using UnityEngine;

public class TrainingStats : MonoBehaviour
{
    public int attackCount = 0;
    public int hitTakenCount = 0;
    public int retreatCount = 0;
    public int idleCount = 0;
    public int approachCount = 0;
    public int strafeCount = 0;

    public int attackThenRetreatCount = 0;
    public int feintCount = 0;

    public bool defeatedTarget = false;
    public bool selfDefeated = false;

    [Header("Attack Then Retreat")]
    public float postAttackRetreatWindow = 3f;

    [Header("Feint")]
    public float approachFeintWindow = 2f;

    private float postAttackRetreatTimer = 0f;
    private bool canCountAttackThenRetreat = false;

    private float approachFeintTimer = 0f;
    private bool canCountApproachFeint = false;

    void Update()
    {
        UpdateAttackThenRetreatTimer();
        UpdateApproachFeintTimer();
    }

    void UpdateAttackThenRetreatTimer()
    {
        if (postAttackRetreatTimer <= 0f)
        {
            return;
        }

        postAttackRetreatTimer -= Time.deltaTime;

        if (postAttackRetreatTimer <= 0f)
        {
            postAttackRetreatTimer = 0f;
            canCountAttackThenRetreat = false;
        }
    }

    void UpdateApproachFeintTimer()
    {
        if (approachFeintTimer <= 0f)
        {
            return;
        }

        approachFeintTimer -= Time.deltaTime;

        if (approachFeintTimer <= 0f)
        {
            approachFeintTimer = 0f;

            if (canCountApproachFeint)
            {
                feintCount++;
                canCountApproachFeint = false;
            }
        }
    }

    public void RecordAttack()
    {
        attackCount++;
        postAttackRetreatTimer = postAttackRetreatWindow;
        canCountAttackThenRetreat = true;

        approachFeintTimer = 0f;
        canCountApproachFeint = false;
    }

    public void RecordHitTaken()
    {
        hitTakenCount++;
    }

    public void RecordRetreat()
    {
        retreatCount++;

        if (canCountAttackThenRetreat && postAttackRetreatTimer > 0f)
        {
            attackThenRetreatCount++;
            feintCount++;
            canCountAttackThenRetreat = false;
        }
    }

    public void RecordIdle()
    {
        idleCount++;
        feintCount++;
    }

    public void RecordApproach()
    {
        approachCount++;

        if (!canCountApproachFeint)
        {
            approachFeintTimer = approachFeintWindow;
            canCountApproachFeint = true;
        }
    }

    public void RecordStrafe()
    {
        strafeCount++;
        feintCount++;
    }

    public void RecordDefeatedTarget()
    {
        defeatedTarget = true;
    }

    public void RecordSelfDefeated()
    {
        selfDefeated = true;
    }

    public void ResetStats()
    {
        attackCount = 0;
        hitTakenCount = 0;
        retreatCount = 0;
        idleCount = 0;
        approachCount = 0;
        strafeCount = 0;
        attackThenRetreatCount = 0;
        feintCount = 0;

        defeatedTarget = false;
        selfDefeated = false;

        postAttackRetreatTimer = 0f;
        canCountAttackThenRetreat = false;
        approachFeintTimer = 0f;
        canCountApproachFeint = false;
    }

    public BattleSnapshot CreateSnapshot(float totalReward, float remainingHealth)
    {
        BattleSnapshot snapshot = new BattleSnapshot();

        snapshot.totalReward = totalReward;
        snapshot.remainingHealth = remainingHealth;
        snapshot.approachCount = approachCount;
        snapshot.attackCount = attackCount;
        snapshot.hitTakenCount = hitTakenCount;
        snapshot.retreatCount = retreatCount;
        snapshot.idleCount = idleCount;
        snapshot.strafeCount = strafeCount;
        snapshot.attackThenRetreatCount = attackThenRetreatCount;
        snapshot.feintCount = feintCount;
        snapshot.defeatedTarget = defeatedTarget;
        snapshot.selfDefeated = selfDefeated;

        return snapshot;
    }

    public void PrintSummary(float totalReward, float remainingHealth)
    {
        Debug.Log("===== 训练总结 =====");
        Debug.Log("总奖励：" + totalReward);
        Debug.Log("剩余血量：" + remainingHealth);
        Debug.Log("靠近次数：" + approachCount);
        Debug.Log("攻击次数：" + attackCount);
        Debug.Log("被击中次数：" + hitTakenCount);
        Debug.Log("后退次数：" + retreatCount);
        Debug.Log("攻击后后退次数：" + attackThenRetreatCount);
        Debug.Log("观察次数：" + idleCount);
        Debug.Log("侧绕次数：" + strafeCount);
        Debug.Log("周旋次数：" + feintCount);
        Debug.Log("是否击败目标：" + defeatedTarget);
        Debug.Log("自己是否倒下：" + selfDefeated);
        Debug.Log("==================");
    }
}

public class BattleSnapshot
{
    public float totalReward;
    public float remainingHealth;
    public float elapsedTime;
    public float attackRate;
    public float pressure;
    public float courage;
    public float alertness;

    public int approachCount;
    public int attackCount;
    public int hitTakenCount;
    public int retreatCount;
    public int idleCount;
    public int strafeCount;
    public int attackThenRetreatCount;
    public int feintCount;

    public bool defeatedTarget;
    public bool selfDefeated;
}
