using UnityEngine;

public enum BeastPersonality
{
    Brute,
    Skirmisher,
    Coward,
    Hunter
}

public class BeastBrain : MonoBehaviour
{
    public Transform target;
    public BeastPersonality personality = BeastPersonality.Brute;

    public float moveSpeed = 2f;
    public float approachSpeedMultiplier = 0.75f;
    public float strafeSpeed = 1.7f;
    public float observeMoveSpeed = 0.8f;
    public float attackRange = 1.6f;
    public float minimumPersonalSpace = 1.25f;
    public float safeDistance = 3f;
    public float maxTargetDistance = 6f;
    public float arenaRadius = 12f;

    [Header("Attack Timing")]
    public float attackDamage = 10f;
    public bool useAnimationHitEvent = true;
    public bool useTimedHitFallback = false;
    public float lightHitDamageMultiplier = 0.12f;
    public float strongHitDamageMultiplier = 0.22f;
    public bool lightHitsCanPlayReaction = true;
    public float attackHitDelay = 0.18f;
    public float attackRecoverTime = 0.28f;
    public float animationEventAttackWindow = 1.1f;
    [Header("Attack HitBox")]
    public Transform attackPoint;
    public float hitBoxForwardOffset = 0.9f;
    public float hitBoxRadius = 0.75f;
    public LayerMask hitBoxLayerMask = ~0;
    public bool requireHurtbox = true;
    public bool showHitBoxGizmo = true;
    public float attackFacingTurnSpeed = 720f;
    public float decisionInterval = 1f;
    public bool showDecisionLog = false;
    public bool showAttackHitDebug = true;

    [Header("Learning Weights")]
    public float approachWeight = 5f;
    public float attackWeight = 3f;
    public float retreatWeight = 1f;
    public float idleWeight = 1f;
    public float strafeWeight = 1f;

    [Header("Personality")]
    public float aggression = 1.2f;
    public float fear = 0.8f;
    public float curiosity = 1f;
    public float patience = 1f;
    public float counterImpulse = 0.35f;
    public float retreatAfterAttackChance = 0.1f;

    [Header("Feint Behavior")]
    public float feintChanceBase = 0.08f;
    public float feintMoveDuration = 0.45f;
    public float feintCooldown = 2.2f;

    [Header("Tactic Plan")]
    public bool useTacticPlan = true;
    public float tacticPlanFollowChance = 0.8f;

    [Header("Emotion")]
    public float anger = 0f;
    public float stress = 0f;

    [Header("Inner Life")]
    public float pressure = 0f;
    public float courage = 0.5f;
    public float alertness = 0f;
    public float pressureChangeSpeed = 1.2f;
    public float courageChangeSpeed = 0.8f;
    public float alertnessChangeSpeed = 1.4f;
    public bool showMindLog = false;

    [Header("Reward")]
    public float hitReward = 10f;
    public float defeatReward = 30f;
    public float tooFarPunishment = -2f;
    public float tooFarPunishmentCooldown = 3f;
    public float arenaPunishmentCooldown = 2f;

    private float decisionTimer = 0f;
    private float tooFarPunishmentTimer = 0f;
    private float arenaPunishmentTimer = 0f;
    private int strafeDirection = 1;

    private TrainingReward rewardSystem;
    private TrainingStats stats;
    private AdviceEffect adviceEffect;
    private string currentAction = "Idle";

    public string CurrentAction
    {
        get { return currentAction; }
    }

    public bool HasRecentlyAttacked
    {
        get { return recentlyAttackedTimer > 0f; }
    }

    private bool hasObserved = false;
    private float defensivePauseTimer = 0f;
    private int consecutiveIdleCount = 0;
    private float recentlyHitTimer = 0f;
    private float recentlyAttackedTimer = 0f;
    private float opportunityAttackCooldown = 0f;
    private float feintMoveTimer = 0f;
    private float feintMoveCooldown = 0f;
    private bool isFeintMoving = false;
    private BeastHealth pendingAttackTarget;
    private float pendingAttackTimer = 0f;
    private bool pendingAttackActive = false;
    private bool pendingAttackHitResolved = false;
    private string activeTacticPlanName = "";
    private int tacticStepIndex = 0;
    private float tacticStepTimer = 0f;
    private bool tacticRetreatIssuedForRecentAttack = false;

    public bool IsTrainingEnded
    {
        get { return false; }
    }

    void Start()
    {
        rewardSystem = GetComponent<TrainingReward>();
        stats = GetComponent<TrainingStats>();
        adviceEffect = GetComponent<AdviceEffect>();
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

        KeepInsideArena();
        DecayEmotion();
        UpdateMindState();
        UpdateDefensivePause();
        UpdatePunishmentCooldowns();
        UpdateRecentTimers();
        UpdatePendingAttack();

        decisionTimer -= Time.deltaTime;

        if (decisionTimer <= 0)
        {
            ChooseAction();
            ResetDecisionTimer();
        }

        ExecuteCurrentAction();
    }

    void ApplyPersonality()
    {
        if (personality == BeastPersonality.Brute)
        {
            aggression = 1.8f;
            fear = 0.4f;
            curiosity = 0.8f;
            patience = 0.5f;
            counterImpulse = 0.65f;
            retreatAfterAttackChance = 0.05f;
            pressure = 0.1f;
            courage = 0.85f;
            alertness = 0.25f;

            approachWeight = 5f;
            attackWeight = 5f;
            retreatWeight = 0.8f;
            idleWeight = 0.8f;
            strafeWeight = 0.6f;
        }
        else if (personality == BeastPersonality.Skirmisher)
        {
            aggression = 1.1f;
            fear = 1.1f;
            curiosity = 1.3f;
            patience = 1.1f;
            counterImpulse = 0.3f;
            retreatAfterAttackChance = 0.55f;
            pressure = 0.25f;
            courage = 0.55f;
            alertness = 0.6f;

            approachWeight = 4f;
            attackWeight = 3f;
            retreatWeight = 3f;
            idleWeight = 1.2f;
            strafeWeight = 2.5f;
        }
        else if (personality == BeastPersonality.Coward)
        {
            aggression = 0.7f;
            fear = 1.8f;
            curiosity = 0.8f;
            patience = 1.4f;
            counterImpulse = 0.15f;
            retreatAfterAttackChance = 0.7f;
            pressure = 0.45f;
            courage = 0.3f;
            alertness = 0.75f;

            approachWeight = 3f;
            attackWeight = 1.8f;
            retreatWeight = 5f;
            idleWeight = 2f;
            strafeWeight = 1.5f;
        }
        else if (personality == BeastPersonality.Hunter)
        {
            aggression = 1.4f;
            fear = 0.9f;
            curiosity = 1.1f;
            patience = 1.8f;
            counterImpulse = 0.35f;
            retreatAfterAttackChance = 0.25f;
            pressure = 0.2f;
            courage = 0.65f;
            alertness = 0.65f;

            approachWeight = 3.5f;
            attackWeight = 4f;
            retreatWeight = 1.5f;
            idleWeight = 3f;
            strafeWeight = 2f;
        }

        ClampAll();

        if (showDecisionLog)
        {
            Debug.Log(gameObject.name + " 性格初始化：" + personality);
        }
    }

    void ChooseAction()
    {
        float distance = Vector3.Distance(transform.position, target.position);
        float healthPercent = GetHealthPercent();

        if (defensivePauseTimer > 0f)
        {
            currentAction = "Idle";
            consecutiveIdleCount++;
            RecordIdle();
            hasObserved = true;

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 保持距离，边移动边观察");
            }

            LogState();
            return;
        }

        if (distance > maxTargetDistance)
        {
            currentAction = "Approach";
            consecutiveIdleCount = 0;
            RecordApproach();

            if (tooFarPunishmentTimer <= 0f)
            {
                AddReward(tooFarPunishment, "离敌人太远");
                tooFarPunishmentTimer = tooFarPunishmentCooldown;
            }

            approachWeight += 0.3f;
            retreatWeight -= 0.3f;
            pressure += 0.08f;
            stress += 0.1f;
            ClampAll();

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 离敌人太远，重新靠近");
            }

            LogState();
            return;
        }

        if (distance < minimumPersonalSpace)
        {
            currentAction = Random.value < 0.65f ? "Retreat" : "Strafe";
            consecutiveIdleCount = 0;
            pressure += 0.08f;
            alertness += 0.06f;

            if (currentAction == "Retreat")
            {
                RecordRetreat();
            }
            else
            {
                RecordStrafe();
                strafeDirection *= -1;
            }

            ClampAll();
            LogState();
            return;
        }

        if (TryChooseActionFromTacticPlan(distance, healthPercent))
        {
            ClampAll();
            LogState();
            return;
        }

        float randomRange = hasObserved ? 0.25f : 1f;

        float approachScore = approachWeight + curiosity + GetAdviceApproachBonus() + GetAdviceCuriosityBonus() + Random.Range(-randomRange, randomRange);
        float attackScore = attackWeight + aggression + anger + GetAdviceAttackBonus() + GetAdviceAggressionBonus() + Random.Range(-randomRange, randomRange);
        float retreatScore = retreatWeight + fear + stress + GetAdviceRetreatBonus() + GetAdviceFearBonus() + Random.Range(-randomRange, randomRange);
        float idleScore = idleWeight + patience + GetAdviceIdleBonus() + GetAdvicePatienceBonus() + Random.Range(-0.5f * randomRange, 0.8f * randomRange);
        float strafeScore = strafeWeight + curiosity + GetAdviceStrafeBonus() + Random.Range(-randomRange, randomRange);

        ApplyMindToScores(ref approachScore, ref attackScore, ref retreatScore, ref idleScore, ref strafeScore, distance, healthPercent);
        ApplyAdviceIntentToScores(ref approachScore, ref attackScore, ref retreatScore, ref idleScore, ref strafeScore, distance, healthPercent);

        if (consecutiveIdleCount >= 2)
        {
            approachScore += 2f;
            attackScore += 1.5f;
            strafeScore += 1.5f;
            idleScore -= 2.5f;
        }

        if (consecutiveIdleCount >= 3)
        {
            approachScore += 4f;
            attackScore += 3f;
            strafeScore += 2f;
            idleScore -= 8f;
        }

        if (distance <= attackRange)
        {
            attackScore += 2f;
            retreatScore += stress * 0.5f;
            strafeScore += 1f;

            if (hasObserved)
            {
                if (pressure > 0.65f || healthPercent < 0.45f)
                {
                    retreatScore += 2f;
                    strafeScore += 1f;
                }
                else
                {
                    attackScore += 2f;
                    strafeScore += 0.5f;
                }
            }
        }
        else if (distance <= safeDistance)
        {
            approachScore += 0.5f;
            attackScore -= 0.5f;
            strafeScore += 2f;

            if (hasObserved)
            {
                approachScore += 1f;
                attackScore += 0.5f;
                strafeScore += 1.5f;
            }
        }
        else
        {
            approachScore += 2f;
            attackScore -= 1f;
            retreatScore -= 2f;
            strafeScore -= 1f;

            if (hasObserved)
            {
                approachScore += 2f;
                idleScore -= 1f;
            }
        }

        if (healthPercent < 0.4f)
        {
            retreatScore += 2f * (fear + GetAdviceFearBonus());
            strafeScore += 1f;
            attackScore -= 1f;
            pressure += 0.08f;
            stress += 0.1f;
        }

        approachScore = Mathf.Max(0.1f, approachScore);
        attackScore = Mathf.Max(0.1f, attackScore);
        retreatScore = Mathf.Max(0.1f, retreatScore);
        idleScore = Mathf.Max(0.1f, idleScore);
        strafeScore = Mathf.Max(0.1f, strafeScore);

        bool usedObservation = hasObserved;
        hasObserved = false;

        float totalScore = approachScore + attackScore + retreatScore + idleScore + strafeScore;
        float randomValue = Random.Range(0, totalScore);

        if (randomValue < approachScore)
        {
            currentAction = "Approach";
            consecutiveIdleCount = 0;
            RecordApproach();

            if (showDecisionLog)
            {
                Debug.Log(usedObservation ? gameObject.name + " 观察后决定靠近" : gameObject.name + " 试探靠近");
            }
        }
        else if (randomValue < approachScore + attackScore)
        {
            currentAction = "Attack";
            consecutiveIdleCount = 0;
            Attack();
        }
        else if (randomValue < approachScore + attackScore + retreatScore)
        {
            currentAction = "Retreat";
            consecutiveIdleCount = 0;
            RecordRetreat();

            if (showDecisionLog)
            {
                Debug.Log(usedObservation ? gameObject.name + " 观察后选择拉开距离" : gameObject.name + " 本能后退");
            }
        }
        else if (randomValue < approachScore + attackScore + retreatScore + strafeScore)
        {
            currentAction = "Strafe";
            consecutiveIdleCount = 0;
            RecordStrafe();

            if (Random.value < 0.35f)
            {
                strafeDirection *= -1;
            }

            if (showDecisionLog)
            {
                Debug.Log(usedObservation ? gameObject.name + " 观察后开始侧绕" : gameObject.name + " 侧向绕行");
            }
        }
        else
        {
            currentAction = "Idle";
            consecutiveIdleCount++;
            RecordIdle();
            hasObserved = true;

            if (Random.value < 0.3f)
            {
                strafeDirection *= -1;
            }

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 移动观察");
            }
        }

        ClampAll();
        LogState();
    }

    void ApplyMindToScores(ref float approachScore, ref float attackScore, ref float retreatScore, ref float idleScore, ref float strafeScore, float distance, float healthPercent)
    {
        float personalityStubbornness = personality == BeastPersonality.Brute ? 0.65f : 1f;

        approachScore += courage * 0.5f - pressure * 0.25f;
        attackScore += courage * 1.2f - pressure * 0.45f;
        retreatScore += pressure * fear * personalityStubbornness + alertness * 0.25f;
        strafeScore += alertness * 0.9f + pressure * 0.25f;
        idleScore += alertness * 0.35f + patience * 0.15f;

        if (recentlyHitTimer > 0f)
        {
            retreatScore += pressure * 0.8f;
            strafeScore += alertness * 0.55f;
            attackScore += counterImpulse * courage * 0.5f;
        }

        if (recentlyAttackedTimer > 0f)
        {
            retreatScore += GetAdviceRetreatAfterAttackBonus() * 1.2f;
            strafeScore += alertness * 0.25f;
        }

        if (distance <= attackRange * 1.05f && courage > pressure)
        {
            attackScore += 0.8f;
        }

        if (healthPercent < 0.35f)
        {
            retreatScore += 1.2f;
            attackScore -= 0.6f;
        }
    }

    void ApplyAdviceIntentToScores(ref float approachScore, ref float attackScore, ref float retreatScore, ref float idleScore, ref float strafeScore, float distance, float healthPercent)
    {
        float attackAdvice = Positive(GetAdviceAttackBonus());
        float approachAdvice = Positive(GetAdviceApproachBonus());
        float retreatAdvice = Positive(GetAdviceRetreatBonus());
        float idleAdvice = Positive(GetAdviceIdleBonus());
        float strafeAdvice = Positive(GetAdviceStrafeBonus());
        float retreatAfterAttackAdvice = Positive(GetAdviceRetreatAfterAttackBonus());
        float aggressionAdvice = Positive(GetAdviceAggressionBonus());
        float fearAdvice = Positive(GetAdviceFearBonus());
        float curiosityAdvice = Positive(GetAdviceCuriosityBonus());
        float patienceAdvice = Positive(GetAdvicePatienceBonus());

        float pressureFactor = Mathf.Clamp01(pressure);
        float courageFactor = Mathf.Clamp01(courage);
        float closeFactor = Mathf.Clamp01(1f - ((distance - attackRange) / Mathf.Max(0.1f, safeDistance - attackRange)));
        float tooFarFactor = distance > safeDistance ? 1f : 0f;

        float skirmishIntent = Mathf.Clamp01(
            strafeAdvice * 0.5f +
            curiosityAdvice * 0.35f +
            idleAdvice * 0.18f +
            patienceAdvice * 0.12f -
            aggressionAdvice * 0.18f
        );

        float hitAndRunIntent = Mathf.Clamp01(
            retreatAfterAttackAdvice * 0.65f +
            attackAdvice * 0.22f +
            retreatAdvice * 0.18f +
            patienceAdvice * 0.12f -
            aggressionAdvice * 0.12f
        );

        float survivalIntent = Mathf.Clamp01(
            fearAdvice * 0.45f +
            retreatAdvice * 0.35f +
            patienceAdvice * 0.25f -
            attackAdvice * 0.12f
        );

        float pressureIntent = Mathf.Clamp01(
            approachAdvice * 0.4f +
            attackAdvice * 0.42f +
            aggressionAdvice * 0.36f -
            retreatAdvice * 0.18f -
            patienceAdvice * 0.12f
        );

        if (skirmishIntent > 0f)
        {
            strafeScore += skirmishIntent * 2.8f;
            idleScore += skirmishIntent * 0.45f;
            retreatScore += skirmishIntent * pressureFactor * 0.25f;

            if (distance <= safeDistance)
            {
                attackScore += skirmishIntent * (0.45f + courageFactor * 0.45f + closeFactor * 0.35f);
            }
            else
            {
                approachScore += skirmishIntent * 1.05f;
            }
        }

        if (hitAndRunIntent > 0f)
        {
            attackScore += hitAndRunIntent * (0.45f + closeFactor * 0.7f);
            strafeScore += hitAndRunIntent * 0.5f;

            if (recentlyAttackedTimer > 0f)
            {
                retreatScore += hitAndRunIntent * 2.2f;
                strafeScore += hitAndRunIntent * 0.6f;
                attackScore -= hitAndRunIntent * 0.35f;
            }
            else if (distance <= safeDistance)
            {
                retreatScore += hitAndRunIntent * pressureFactor * 0.75f;
            }
        }

        if (survivalIntent > 0f)
        {
            retreatScore += survivalIntent * (1.4f + pressureFactor * 1.3f);
            strafeScore += survivalIntent * 0.75f;
            idleScore += survivalIntent * 0.35f;
            attackScore -= survivalIntent * (0.45f + pressureFactor * 0.35f);

            if (healthPercent > 0.65f && distance <= attackRange)
            {
                attackScore += survivalIntent * 0.25f;
            }
        }

        if (pressureIntent > 0f)
        {
            approachScore += pressureIntent * (1f + tooFarFactor);
            attackScore += pressureIntent * (1.3f + closeFactor * 0.7f);
            retreatScore -= pressureIntent * 0.8f;
            idleScore -= pressureIntent * 0.55f;
        }
    }

    bool TryChooseActionFromTacticPlan(float distance, float healthPercent)
    {
        if (!useTacticPlan || adviceEffect == null || adviceEffect.actionSequence == null || adviceEffect.actionSequence.Length == 0)
        {
            return false;
        }

        SyncTacticPlan();

        if (recentlyAttackedTimer > 0f && !tacticRetreatIssuedForRecentAttack && TacticWantsRetreatAfterAttack())
        {
            currentAction = "Retreat";
            consecutiveIdleCount = 0;
            tacticStepTimer = 0.55f;
            tacticRetreatIssuedForRecentAttack = true;
            RecordRetreat();
            return true;
        }

        if (tacticStepIndex >= adviceEffect.actionSequence.Length)
        {
            tacticStepIndex = 0;
        }

        if (tacticStepTimer > 0f)
        {
            return false;
        }

        if (Random.value > Mathf.Clamp01(tacticPlanFollowChance))
        {
            return false;
        }

        for (int i = 0; i < adviceEffect.actionSequence.Length; i++)
        {
            LLMActionStep step = adviceEffect.actionSequence[tacticStepIndex];
            tacticStepIndex = (tacticStepIndex + 1) % adviceEffect.actionSequence.Length;

            if (step == null || string.IsNullOrWhiteSpace(step.action))
            {
                continue;
            }

            if (!IsTacticConditionMet(step.condition, distance, healthPercent))
            {
                continue;
            }

            return ApplyTacticStep(step, distance);
        }

        return false;
    }

    bool TacticWantsRetreatAfterAttack()
    {
        if (adviceEffect == null)
        {
            return false;
        }

        if (adviceEffect.actionSequence != null)
        {
            for (int i = 0; i < adviceEffect.actionSequence.Length; i++)
            {
                LLMActionStep step = adviceEffect.actionSequence[i];

                if (step == null)
                {
                    continue;
                }

                if (TextEquals(step.action, "retreat") && TextContains(step.condition, "after_attack"))
                {
                    return true;
                }

                if (TextEquals(step.action, "attack_then_retreat"))
                {
                    return true;
                }
            }
        }

        if (adviceEffect.ruleChanges != null)
        {
            for (int i = 0; i < adviceEffect.ruleChanges.Length; i++)
            {
                LLMRuleChange rule = adviceEffect.ruleChanges[i];

                if (rule == null)
                {
                    continue;
                }

                if (TextContains(rule.rule, "after_attack") && TextContains(rule.change, "retreat"))
                {
                    return true;
                }
            }
        }

        return false;
    }

    bool TacticAvoidsContinuousAttack()
    {
        if (adviceEffect == null || adviceEffect.ruleChanges == null)
        {
            return false;
        }

        if (adviceEffect.ruleChanges != null)
        {
            for (int i = 0; i < adviceEffect.ruleChanges.Length; i++)
            {
                LLMRuleChange rule = adviceEffect.ruleChanges[i];

                if (rule != null && TextContains(rule.change, "continuous_attack"))
                {
                    return true;
                }
            }
        }

        return false;
    }

    bool TextEquals(string value, string expected)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Trim().ToLower() == expected;
    }

    bool TextContains(string value, string keyword)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Trim().ToLower().Contains(keyword);
    }

    void SyncTacticPlan()
    {
        string planName = adviceEffect == null ? "" : adviceEffect.adviceName;

        if (activeTacticPlanName == planName)
        {
            return;
        }

        activeTacticPlanName = planName;
        tacticStepIndex = 0;
        tacticStepTimer = 0f;
    }

    bool IsTacticConditionMet(string condition, float distance, float healthPercent)
    {
        if (string.IsNullOrWhiteSpace(condition) || condition == "start")
        {
            return true;
        }

        string cleanCondition = condition.Trim().ToLower();

        if (cleanCondition == "enemy_far")
        {
            return distance > safeDistance;
        }

        if (cleanCondition == "enemy_close")
        {
            return distance <= safeDistance;
        }

        if (cleanCondition == "in_attack_range")
        {
            return distance <= attackRange;
        }

        if (cleanCondition == "after_attack")
        {
            return recentlyAttackedTimer > 0f;
        }

        if (cleanCondition == "after_hit")
        {
            return recentlyHitTimer > 0f;
        }

        if (cleanCondition == "low_health")
        {
            return healthPercent < 0.45f;
        }

        if (cleanCondition == "pressure_high")
        {
            return pressure > 0.65f;
        }

        if (cleanCondition == "opportunity")
        {
            return distance <= attackRange * 1.15f && recentlyAttackedTimer <= 0f;
        }

        return true;
    }

    bool ApplyTacticStep(LLMActionStep step, float distance)
    {
        string action = step.action.Trim().ToLower();
        tacticStepTimer = Mathf.Max(0.2f, step.duration);

        if (action == "approach")
        {
            currentAction = "Approach";
            consecutiveIdleCount = 0;
            RecordApproach();
            return true;
        }

        if (action == "strafe" || action == "circle")
        {
            currentAction = "Strafe";
            consecutiveIdleCount = 0;
            RecordStrafe();
            return true;
        }

        if (action == "observe")
        {
            currentAction = "Idle";
            consecutiveIdleCount++;
            RecordIdle();
            hasObserved = true;
            return true;
        }

        if (action == "retreat")
        {
            currentAction = "Retreat";
            consecutiveIdleCount = 0;
            RecordRetreat();
            return true;
        }

        if (action == "feint")
        {
            if (distance > attackRange * 0.8f && distance <= safeDistance * 1.2f)
            {
                isFeintMoving = true;
                feintMoveTimer = feintMoveDuration;
                feintMoveCooldown = feintCooldown;
                currentAction = "Feint";
                consecutiveIdleCount = 0;
                RecordApproach();
                return true;
            }

            currentAction = "Strafe";
            consecutiveIdleCount = 0;
            RecordStrafe();
            return true;
        }

        if (action == "attack")
        {
            currentAction = "Attack";
            consecutiveIdleCount = 0;

            if (distance <= attackRange)
            {
                Attack();
            }
            else
            {
                currentAction = "Approach";
                RecordApproach();
            }

            return true;
        }

        return false;
    }

    void ExecuteCurrentAction()
    {
        if (pendingAttackActive)
        {
            FaceAttackTarget();
            return;
        }

        if (ShouldCreateSpaceNow())
        {
            MoveAwayFromTarget();
            return;
        }

        if (isFeintMoving)
        {
            ExecuteFeintMove();
            return;
        }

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
        else if (currentAction == "Idle")
        {
            ObserveAroundTarget();
        }
    }

    bool ShouldCreateSpaceNow()
    {
        if (target == null || currentAction == "Attack" || currentAction == "Retreat")
        {
            return false;
        }

        float distance = Vector3.Distance(transform.position, target.position);
        return distance < minimumPersonalSpace * 0.85f;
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

        transform.position += direction * moveSpeed * approachSpeedMultiplier * Time.deltaTime;
        transform.forward = direction;
    }

    void MoveAwayFromTarget()
    {
        float distance = Vector3.Distance(transform.position, target.position);

        if (distance >= safeDistance)
        {
            currentAction = "Idle";
            defensivePauseTimer = 0.6f;
            hasObserved = true;

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 已经拉开安全距离，边移动边观察");
            }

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

        TryStartFeintMove(toTarget.magnitude);

        if (!isFeintMoving)
        {
            TryOpportunityAttack(toTarget.magnitude);
        }
    }

    void ObserveAroundTarget()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0;

        if (toTarget.sqrMagnitude < 0.01f)
        {
            return;
        }

        float distance = toTarget.magnitude;
        Vector3 forward = toTarget.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward) * strafeDirection;

        Vector3 movement = side * observeMoveSpeed;

        if (distance < attackRange * 0.9f)
        {
            movement += -forward * observeMoveSpeed * 0.45f;
        }
        else if (distance > safeDistance)
        {
            movement += forward * observeMoveSpeed * 0.35f;
        }

        transform.position += movement * Time.deltaTime;
        transform.forward = forward;

        TryStartFeintMove(distance);
    }

    void ExecuteFeintMove()
    {
        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0;

        if (toTarget.sqrMagnitude < 0.01f)
        {
            return;
        }

        Vector3 forward = toTarget.normalized;
        Vector3 side = Vector3.Cross(Vector3.up, forward) * strafeDirection;
        Vector3 movement = forward * moveSpeed * 0.55f + side * strafeSpeed * 0.45f;

        transform.position += movement * Time.deltaTime;
        transform.forward = forward;
    }

    void Attack()
    {
        if (pendingAttackActive)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance > attackRange)
        {
            currentAction = "Approach";
            consecutiveIdleCount = 0;
            RecordApproach();

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 想攻击，但距离不够，继续靠近");
            }

            attackWeight -= 0.2f;
            approachWeight += 0.2f;
            pressure += 0.05f;
            stress += 0.1f;
            ClampAll();
            return;
        }

        BeastHealth targetHealth = target.GetComponent<BeastHealth>();

        if (targetHealth == null || targetHealth.isDead)
        {
            return;
        }

        if (stats != null)
        {
            stats.RecordAttack();
        }

        pendingAttackTarget = targetHealth;
        pendingAttackTimer = 0f;
        pendingAttackActive = true;
        pendingAttackHitResolved = false;
        recentlyAttackedTimer = 1.5f;
        tacticRetreatIssuedForRecentAttack = false;
    }

    void UpdatePendingAttack()
    {
        if (!pendingAttackActive)
        {
            return;
        }

        pendingAttackTimer += Time.deltaTime;

        if (!useAnimationHitEvent && !pendingAttackHitResolved && pendingAttackTimer >= Mathf.Max(0f, attackHitDelay))
        {
            ResolvePendingAttack(1f, true, true);
        }

        if (useAnimationHitEvent && useTimedHitFallback && !pendingAttackHitResolved && pendingAttackTimer >= Mathf.Max(0f, attackHitDelay))
        {
            ResolvePendingAttack(1f, true, true);
        }

        float attackWindow = Mathf.Max(0f, attackHitDelay) + Mathf.Max(0.05f, attackRecoverTime);

        if (useAnimationHitEvent)
        {
            attackWindow = Mathf.Max(attackWindow, animationEventAttackWindow);
        }

        if (pendingAttackTimer >= attackWindow)
        {
            EndPendingAttack();
        }
    }

    void ResolvePendingAttack(float damageMultiplier, bool playHitReaction, bool applyCombatResult)
    {
        if (!pendingAttackActive)
        {
            if (showAttackHitDebug)
            {
                Debug.LogWarning(gameObject.name + " hit event ignored: no pending attack");
            }

            return;
        }

        pendingAttackHitResolved = true;

        BeastHealth targetHealth = pendingAttackTarget;

        if (targetHealth == null || targetHealth.isDead)
        {
            if (showAttackHitDebug)
            {
                Debug.LogWarning(gameObject.name + " hit event ignored: target health missing or dead");
            }

            return;
        }

        BeastHealth hitTarget = FindTargetInHitBox();

        if (hitTarget == null)
        {
            if (showAttackHitDebug)
            {
                Debug.LogWarning(gameObject.name + " hit event missed. center=" + GetHitBoxCenter() + " radius=" + hitBoxRadius);
            }

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 出拳落空，目标不在命中盒内");
            }

            pressure += 0.04f;
            stress += 0.05f;
            ClampAll();
            return;
        }

        targetHealth = hitTarget;
        if (showAttackHitDebug)
        {
            Debug.Log(gameObject.name + " hit confirmed. multiplier=" + damageMultiplier + " reaction=" + playHitReaction);
        }

        targetHealth.TakeDamage(attackDamage * Mathf.Max(0f, damageMultiplier));
        TriggerTargetDamageVisual(targetHealth, playHitReaction);

        if (targetHealth.isDead)
        {
            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 击败了 " + target.name);
            }

            AddReward(defeatReward, "击败敌人");

            if (stats != null)
            {
                stats.RecordDefeatedTarget();
            }

            attackWeight += 1f;
            aggression += 0.1f;
            courage += 0.25f;
            pressure -= 0.25f;
            anger = 0f;
            ClampAll();
            return;
        }

        if (showDecisionLog)
        {
            Debug.Log(gameObject.name + " 咬中了 " + target.name);
        }

        if (!applyCombatResult)
        {
            return;
        }

        AddReward(hitReward, "攻击命中");

        attackWeight += 0.5f;
        courage += 0.18f;
        pressure -= 0.12f;
        anger -= 0.2f;
        stress -= 0.1f;

        float finalRetreatChance = CalculateRetreatAfterAttackChance(targetHealth);

        if (Random.value < finalRetreatChance)
        {
            currentAction = "Retreat";
            RecordRetreat();

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 想起建议，咬中后拉开距离");
            }
        }

        ClampAll();
    }

    public void AnimationHitFrame()
    {
        if (showAttackHitDebug)
        {
            Debug.Log(gameObject.name + " BeastBrain received AnimationHitFrame. pending=" + pendingAttackActive);
        }

        AnimationStrongHitFrame();
    }

    public void AnimationLightHitFrame()
    {
        if (showAttackHitDebug)
        {
            Debug.Log(gameObject.name + " BeastBrain received AnimationLightHitFrame. pending=" + pendingAttackActive);
        }

        if (!pendingAttackActive)
        {
            return;
        }

        ResolvePendingAttack(lightHitDamageMultiplier, lightHitsCanPlayReaction, false);
    }

    public void AnimationStrongHitFrame()
    {
        if (showAttackHitDebug)
        {
            Debug.Log(gameObject.name + " BeastBrain received AnimationStrongHitFrame. pending=" + pendingAttackActive);
        }

        if (!pendingAttackActive)
        {
            return;
        }

        ResolvePendingAttack(strongHitDamageMultiplier, true, true);
    }

    void EndPendingAttack()
    {
        pendingAttackActive = false;
        pendingAttackHitResolved = false;
        pendingAttackTimer = 0f;
        pendingAttackTarget = null;

        if (currentAction == "Attack")
        {
            currentAction = "Idle";
        }
    }

    void FaceAttackTarget()
    {
        Transform lookTarget = target;

        if (pendingAttackTarget != null)
        {
            lookTarget = pendingAttackTarget.transform;
        }

        if (lookTarget == null)
        {
            return;
        }

        Vector3 direction = lookTarget.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, attackFacingTurnSpeed * Time.deltaTime);

        if (attackPoint != null)
        {
            attackPoint.rotation = targetRotation;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!showHitBoxGizmo)
        {
            return;
        }

        Gizmos.color = new Color(1f, 0.25f, 0.1f, 0.35f);
        Vector3 hitCenter = GetHitBoxCenter();
        Gizmos.DrawSphere(hitCenter, hitBoxRadius);
    }

    Vector3 GetHitBoxCenter()
    {
        if (attackPoint != null)
        {
            return attackPoint.position;
        }

        return transform.position + transform.forward * hitBoxForwardOffset;
    }

    BeastHealth FindTargetInHitBox()
    {
        if (pendingAttackTarget == null || pendingAttackTarget.isDead)
        {
            return null;
        }

        Vector3 hitCenter = GetHitBoxCenter();
        Collider[] hits = Physics.OverlapSphere(hitCenter, hitBoxRadius, hitBoxLayerMask, QueryTriggerInteraction.Collide);

        if (showAttackHitDebug)
        {
            float targetDistance = Vector3.Distance(hitCenter, pendingAttackTarget.transform.position);
            Debug.Log(gameObject.name + " hitbox scan. center=" + hitCenter + " radius=" + hitBoxRadius + " targetDistance=" + targetDistance.ToString("0.00") + " colliders=" + hits.Length);
        }

        for (int i = 0; i < hits.Length; i++)
        {
            BeastHurtbox hurtbox = hits[i].GetComponentInParent<BeastHurtbox>();

            if (hurtbox == null)
            {
                BeastHealth colliderHealth = hits[i].GetComponentInParent<BeastHealth>();

                if (colliderHealth != null && colliderHealth != pendingAttackTarget)
                {
                    if (showAttackHitDebug)
                    {
                        Debug.Log(gameObject.name + " ignored own collider: " + hits[i].name);
                    }

                    continue;
                }

                if (showAttackHitDebug)
                {
                    Debug.Log(gameObject.name + " ignored collider without BeastHurtbox: " + hits[i].name);
                }

                continue;
            }

            if (hurtbox.ownerHealth == pendingAttackTarget)
            {
                if (showAttackHitDebug)
                {
                    Debug.Log(gameObject.name + " found target hurtbox: " + hurtbox.name);
                }

                return pendingAttackTarget;
            }

            if (showAttackHitDebug)
            {
                string ownerName = hurtbox.ownerHealth == null ? "null" : hurtbox.ownerHealth.name;
                Debug.Log(gameObject.name + " ignored other hurtbox: " + hurtbox.name + " owner=" + ownerName);
            }
        }

        if (requireHurtbox)
        {
            return null;
        }

        Collider[] targetColliders = pendingAttackTarget.GetComponentsInChildren<Collider>();

        for (int i = 0; i < targetColliders.Length; i++)
        {
            Collider targetCollider = targetColliders[i];

            if (targetCollider == null || !targetCollider.enabled)
            {
                continue;
            }

            Vector3 closestPoint = targetCollider.ClosestPoint(hitCenter);
            float sqrDistance = (closestPoint - hitCenter).sqrMagnitude;

            if (sqrDistance <= hitBoxRadius * hitBoxRadius)
            {
                return pendingAttackTarget;
            }
        }

        return null;
    }

    void TriggerTargetDamageVisual(BeastHealth targetHealth, bool playHitReaction)
    {
        if (targetHealth == null)
        {
            return;
        }

        BeastAnimator[] animators = targetHealth.GetComponentsInChildren<BeastAnimator>();

        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] == null)
            {
                continue;
            }

            if (targetHealth.isDead)
            {
                animators[i].TriggerKnockdownReaction();
            }
            else if (playHitReaction)
            {
                animators[i].TriggerHitReaction();
            }
        }
    }

    void TryOpportunityAttack(float distance)
    {
        if (opportunityAttackCooldown > 0f)
        {
            return;
        }

        if (distance > attackRange * 1.05f)
        {
            return;
        }

        if (recentlyAttackedTimer > 0f)
        {
            return;
        }

        float chance = 0.05f;
        chance += courage * 0.16f;
        chance += alertness * 0.08f;
        chance += Positive(GetAdviceAttackBonus()) * 0.16f;
        chance += Positive(GetAdviceCuriosityBonus()) * 0.14f;
        chance += Positive(GetAdviceStrafeBonus()) * 0.14f;
        chance += Positive(GetAdviceIdleBonus()) * 0.08f;
        chance += Positive(GetAdviceRetreatAfterAttackBonus()) * 0.07f;
        chance -= pressure * 0.12f;

        if (hasObserved)
        {
            chance += 0.1f;
        }

        if (GetAdviceRetreatBonus() > 0.45f && GetAdviceAttackBonus() < 0f)
        {
            chance -= 0.08f;
        }

        if (personality == BeastPersonality.Brute)
        {
            chance += 0.06f;
        }
        else if (personality == BeastPersonality.Coward)
        {
            chance -= 0.05f;
        }

        chance = Mathf.Clamp(chance, 0.02f, 0.38f);

        if (Random.value < chance)
        {
            currentAction = "Attack";
            opportunityAttackCooldown = Random.Range(1.2f, 2.2f);

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 侧绕中发现机会，突然出手");
            }

            Attack();
        }
    }

    void TryStartFeintMove(float distance)
    {
        if (feintMoveCooldown > 0f || isFeintMoving || recentlyAttackedTimer > 0f)
        {
            return;
        }

        if (distance <= attackRange * 0.85f || distance > safeDistance * 1.2f)
        {
            return;
        }

        float chance = feintChanceBase;
        chance += Positive(GetAdviceStrafeBonus()) * 0.12f;
        chance += Positive(GetAdviceIdleBonus()) * 0.08f;
        chance += Positive(GetAdviceCuriosityBonus()) * 0.12f;
        chance += Positive(GetAdviceRetreatAfterAttackBonus()) * 0.06f;
        chance += alertness * 0.06f;
        chance -= Positive(GetAdviceAggressionBonus()) * 0.06f;
        chance -= pressure * 0.04f;

        if (personality == BeastPersonality.Skirmisher)
        {
            chance += 0.04f;
        }

        chance = Mathf.Clamp(chance, 0.02f, 0.24f);

        if (Random.value < chance)
        {
            isFeintMoving = true;
            feintMoveTimer = feintMoveDuration;
            feintMoveCooldown = feintCooldown;
            currentAction = "Feint";
            RecordApproach();

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " feint move");
            }
        }
    }

    float CalculateRetreatAfterAttackChance(BeastHealth targetHealth)
    {
        float chance = retreatAfterAttackChance;
        chance += GetAdviceRetreatAfterAttackBonus() * 0.82f;
        chance += Positive(GetAdviceRetreatBonus()) * 0.18f;
        chance += Positive(GetAdvicePatienceBonus()) * 0.12f;
        chance += Positive(GetAdviceStrafeBonus()) * 0.1f;
        chance -= Positive(GetAdviceAggressionBonus()) * 0.16f;
        chance += pressure * 0.22f;
        chance += alertness * 0.12f;
        chance -= courage * 0.12f;

        if (recentlyHitTimer > 0f)
        {
            chance += 0.08f;
        }

        if (targetHealth != null && targetHealth.maxHealth > 0f)
        {
            float targetHealthPercent = targetHealth.currentHealth / targetHealth.maxHealth;

            if (targetHealthPercent < 0.25f)
            {
                chance -= 0.18f;
            }
        }

        if (personality == BeastPersonality.Brute)
        {
            chance -= 0.12f;
        }
        else if (personality == BeastPersonality.Skirmisher)
        {
            chance += 0.12f;
        }
        else if (personality == BeastPersonality.Coward)
        {
            chance += 0.18f;
        }

        if (TacticWantsRetreatAfterAttack())
        {
            chance = Mathf.Max(chance, 0.86f);
        }

        return Mathf.Clamp(chance, 0.08f, 0.9f);
    }

    public void ReceivePunishment(float punishment, string reason)
    {
        if (stats != null)
        {
            stats.RecordHitTaken();
        }

        AddReward(punishment, reason);

        recentlyHitTimer = 2f;
        pressure += 0.55f;
        alertness += 0.35f;
        courage -= 0.22f;
        stress += 0.4f;
        anger += 0.3f;
        retreatWeight += 0.3f;
        attackWeight -= 0.1f;

        float finalCounterImpulse = counterImpulse + GetAdviceCounterImpulseBonus();
        finalCounterImpulse = Mathf.Clamp01(finalCounterImpulse);

        if (Random.value < finalCounterImpulse)
        {
            attackWeight += 0.4f;
            courage += 0.1f;

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 被打后有点上头，反而想反击");
            }
        }
        else
        {
            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 被打后变得紧张，开始重新判断距离");
            }
        }

        ClampAll();
    }

    void UpdateMindState()
    {
        if (target == null)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);
        float healthPercent = GetHealthPercent();

        float targetPressure = 0.15f;
        float targetAlertness = 0.2f;
        float targetCourage = 0.55f;

        if (distance < attackRange)
        {
            targetPressure += 0.55f;
            targetAlertness += 0.5f;
        }
        else if (distance < safeDistance)
        {
            targetPressure += 0.25f;
            targetAlertness += 0.35f;
        }

        if (healthPercent < 0.5f)
        {
            targetPressure += 0.45f;
            targetCourage -= 0.25f;
        }

        if (recentlyHitTimer > 0f)
        {
            targetPressure += 0.35f;
            targetAlertness += 0.35f;
            targetCourage -= 0.15f;
        }

        if (recentlyAttackedTimer > 0f)
        {
            targetCourage += 0.25f;
            targetAlertness += 0.15f;
        }

        if (personality == BeastPersonality.Brute)
        {
            targetPressure *= 0.75f;
            targetCourage += 0.25f;
        }
        else if (personality == BeastPersonality.Coward)
        {
            targetPressure *= 1.25f;
            targetCourage -= 0.15f;
        }
        else if (personality == BeastPersonality.Hunter)
        {
            targetAlertness += 0.2f;
        }

        pressure = Mathf.MoveTowards(pressure, targetPressure, pressureChangeSpeed * Time.deltaTime);
        courage = Mathf.MoveTowards(courage, targetCourage, courageChangeSpeed * Time.deltaTime);
        alertness = Mathf.MoveTowards(alertness, targetAlertness, alertnessChangeSpeed * Time.deltaTime);

        ClampAll();
    }

    void KeepInsideArena()
    {
        Vector3 flatPosition = new Vector3(transform.position.x, 0, transform.position.z);

        if (flatPosition.magnitude > arenaRadius)
        {
            Vector3 limitedPosition = flatPosition.normalized * arenaRadius;
            transform.position = new Vector3(limitedPosition.x, transform.position.y, limitedPosition.z);

            currentAction = "Approach";

            if (arenaPunishmentTimer <= 0f)
            {
                AddReward(-3f, "离开角斗场边界");
                arenaPunishmentTimer = arenaPunishmentCooldown;
            }

            pressure += 0.25f;
            stress += 0.3f;
            retreatWeight -= 0.5f;
            approachWeight += 0.5f;

            ClampAll();

            if (showDecisionLog)
            {
                Debug.Log(gameObject.name + " 撞到边界，被迫回到战斗");
            }
        }
    }

    void UpdateDefensivePause()
    {
        if (defensivePauseTimer > 0f)
        {
            defensivePauseTimer -= Time.deltaTime;

            if (defensivePauseTimer < 0f)
            {
                defensivePauseTimer = 0f;
            }
        }
    }

    void UpdatePunishmentCooldowns()
    {
        if (tooFarPunishmentTimer > 0f)
        {
            tooFarPunishmentTimer -= Time.deltaTime;

            if (tooFarPunishmentTimer < 0f)
            {
                tooFarPunishmentTimer = 0f;
            }
        }

        if (arenaPunishmentTimer > 0f)
        {
            arenaPunishmentTimer -= Time.deltaTime;

            if (arenaPunishmentTimer < 0f)
            {
                arenaPunishmentTimer = 0f;
            }
        }
    }

    void UpdateRecentTimers()
    {
        if (recentlyHitTimer > 0f)
        {
            recentlyHitTimer -= Time.deltaTime;
        }

        if (recentlyAttackedTimer > 0f)
        {
            recentlyAttackedTimer -= Time.deltaTime;

            if (recentlyAttackedTimer <= 0f)
            {
                tacticRetreatIssuedForRecentAttack = false;
            }
        }

        if (opportunityAttackCooldown > 0f)
        {
            opportunityAttackCooldown -= Time.deltaTime;
        }

        if (tacticStepTimer > 0f)
        {
            tacticStepTimer -= Time.deltaTime;
        }

        if (feintMoveCooldown > 0f)
        {
            feintMoveCooldown -= Time.deltaTime;
        }

        if (feintMoveTimer > 0f)
        {
            feintMoveTimer -= Time.deltaTime;

            if (feintMoveTimer <= 0f)
            {
                isFeintMoving = false;
                currentAction = "Strafe";
            }
        }
    }

    void DecayEmotion()
    {
        anger -= Time.deltaTime * 0.15f;
        stress -= Time.deltaTime * 0.1f;

        if (anger < 0f)
        {
            anger = 0f;
        }

        if (stress < 0f)
        {
            stress = 0f;
        }
    }

    void ResetDecisionTimer()
    {
        float minInterval = Mathf.Lerp(0.95f, 0.5f, alertness);
        float maxInterval = Mathf.Lerp(1.25f, 0.8f, alertness);
        decisionTimer = Random.Range(minInterval, maxInterval);
    }

    float GetHealthPercent()
    {
        BeastHealth health = GetComponent<BeastHealth>();

        if (health == null || health.maxHealth <= 0)
        {
            return 1f;
        }

        return health.currentHealth / health.maxHealth;
    }

    void AddReward(float value, string reason)
    {
        if (rewardSystem != null)
        {
            rewardSystem.AddReward(value, reason);
        }
    }

    void RecordApproach()
    {
        if (stats != null)
        {
            stats.RecordApproach();
        }
    }

    void RecordRetreat()
    {
        if (stats != null)
        {
            stats.RecordRetreat();
        }
    }

    void RecordIdle()
    {
        if (stats != null)
        {
            stats.RecordIdle();
        }
    }

    void RecordStrafe()
    {
        if (stats != null)
        {
            stats.RecordStrafe();
        }
    }

    public string GetMindStateText()
    {
        return "压力=" + FormatOneDecimal(pressure) +
               "，勇气=" + FormatOneDecimal(courage) +
               "，警觉=" + FormatOneDecimal(alertness);
    }

    float Positive(float value)
    {
        return Mathf.Max(0f, value);
    }

    float GetAdviceApproachBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.approachWeightBonus;
    }

    float GetAdviceAttackBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.attackWeightBonus;
    }

    float GetAdviceRetreatBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.retreatWeightBonus;
    }

    float GetAdviceIdleBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.idleWeightBonus;
    }

    float GetAdviceStrafeBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.strafeWeightBonus;
    }

    float GetAdviceRetreatAfterAttackBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.retreatAfterAttackBonus;
    }

    float GetAdviceCounterImpulseBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.counterImpulseBonus;
    }

    float GetAdviceAggressionBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.aggressionBonus;
    }

    float GetAdviceFearBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.fearBonus;
    }

    float GetAdviceCuriosityBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.curiosityBonus;
    }

    float GetAdvicePatienceBonus()
    {
        return adviceEffect == null ? 0f : adviceEffect.patienceBonus;
    }

    void ClampAll()
    {
        approachWeight = Mathf.Clamp(approachWeight, 0.5f, 20f);
        attackWeight = Mathf.Clamp(attackWeight, 0.5f, 20f);
        retreatWeight = Mathf.Clamp(retreatWeight, 0.5f, 20f);
        idleWeight = Mathf.Clamp(idleWeight, 0.5f, 20f);
        strafeWeight = Mathf.Clamp(strafeWeight, 0.5f, 20f);

        aggression = Mathf.Clamp(aggression, 0.2f, 3f);
        fear = Mathf.Clamp(fear, 0.2f, 3f);
        curiosity = Mathf.Clamp(curiosity, 0.2f, 3f);
        patience = Mathf.Clamp(patience, 0.2f, 3f);

        counterImpulse = Mathf.Clamp01(counterImpulse);
        retreatAfterAttackChance = Mathf.Clamp01(retreatAfterAttackChance);

        anger = Mathf.Clamp(anger, 0f, 5f);
        stress = Mathf.Clamp(stress, 0f, 5f);

        pressure = Mathf.Clamp01(pressure);
        courage = Mathf.Clamp01(courage);
        alertness = Mathf.Clamp01(alertness);
    }

    void LogState()
    {
        if (!showDecisionLog)
        {
            return;
        }

        string adviceName = adviceEffect == null ? "无建议" : adviceEffect.adviceName;

        Debug.Log(
            "性格：" + personality +
            " | 建议：" + adviceName +
            " | 行动：" + currentAction +
            " | 权重：靠近 " + FormatOneDecimal(approachWeight) +
            "，攻击 " + FormatOneDecimal(attackWeight) +
            "，后退 " + FormatOneDecimal(retreatWeight) +
            "，观察 " + FormatOneDecimal(idleWeight) +
            "，侧绕 " + FormatOneDecimal(strafeWeight) +
            " | 内在：" + GetMindStateText() +
            " | 情绪：愤怒 " + FormatOneDecimal(anger) +
            "，压力旧值 " + FormatOneDecimal(stress)
        );
    }

    string FormatOneDecimal(float value)
    {
        return value.ToString("0.0");
    }

    public void RestartBattle()
    {
        decisionTimer = 0f;
        tooFarPunishmentTimer = 0f;
        arenaPunishmentTimer = 0f;
        currentAction = "Idle";
        strafeDirection = 1;

        anger = 0f;
        stress = 0f;
        hasObserved = false;
        defensivePauseTimer = 0f;
        consecutiveIdleCount = 0;
        recentlyHitTimer = 0f;
        recentlyAttackedTimer = 0f;
        opportunityAttackCooldown = 0f;
        feintMoveTimer = 0f;
        feintMoveCooldown = 0f;
        isFeintMoving = false;
        pendingAttackTarget = null;
        pendingAttackTimer = 0f;
        pendingAttackActive = false;
        pendingAttackHitResolved = false;
        tacticRetreatIssuedForRecentAttack = false;
        activeTacticPlanName = "";
        tacticStepIndex = 0;
        tacticStepTimer = 0f;

        BeastAnimator[] animators = GetComponentsInChildren<BeastAnimator>();

        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i] != null)
            {
                animators[i].ResetCombatVisuals();
            }
        }

        ApplyPersonality();

        if (showDecisionLog)
        {
            Debug.Log(gameObject.name + " 准备重新挑战");
        }
    }
}
