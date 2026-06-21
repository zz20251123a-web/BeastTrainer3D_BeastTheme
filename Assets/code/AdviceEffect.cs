using UnityEngine;

public class AdviceEffect : MonoBehaviour
{
    public string adviceName = "无建议";
    public string explanation = "当前没有赛前建议。";

    public LLMActionStep[] actionSequence = new LLMActionStep[0];
    public LLMRuleChange[] ruleChanges = new LLMRuleChange[0];

    public float approachWeightBonus = 0f;
    public float attackWeightBonus = 0f;
    public float retreatWeightBonus = 0f;
    public float idleWeightBonus = 0f;
    public float strafeWeightBonus = 0f;

    public float retreatAfterAttackBonus = 0f;
    public float counterImpulseBonus = 0f;

    public float aggressionBonus = 0f;
    public float fearBonus = 0f;
    public float curiosityBonus = 0f;
    public float patienceBonus = 0f;

    [Header("Advice Influence")]
    public float adviceDuration = 14f;
    public float adviceStrength = 1f;
    public bool showAdviceLog = false;

    private float remainingTime = 0f;

    private float targetApproachBonus = 0f;
    private float targetAttackBonus = 0f;
    private float targetRetreatBonus = 0f;
    private float targetIdleBonus = 0f;
    private float targetStrafeBonus = 0f;

    private float targetRetreatAfterAttackBonus = 0f;
    private float targetCounterImpulseBonus = 0f;

    private float targetAggressionBonus = 0f;
    private float targetFearBonus = 0f;
    private float targetCuriosityBonus = 0f;
    private float targetPatienceBonus = 0f;

    void Update()
    {
        if (remainingTime <= 0f)
        {
            return;
        }

        remainingTime -= Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            SetCurrentBonuses(0f);
            actionSequence = new LLMActionStep[0];
            ruleChanges = new LLMRuleChange[0];
            explanation = "建议影响已经消退，但本场建议仍然记录为：" + adviceName;
            return;
        }

        float influence = Mathf.Clamp01(remainingTime / adviceDuration) * adviceStrength;
        SetCurrentBonuses(influence);
    }

    public void ClearAdvice()
    {
        adviceName = "无建议";
        explanation = "当前没有赛前建议。";
        actionSequence = new LLMActionStep[0];
        ruleChanges = new LLMRuleChange[0];
        remainingTime = 0f;

        targetApproachBonus = 0f;
        targetAttackBonus = 0f;
        targetRetreatBonus = 0f;
        targetIdleBonus = 0f;
        targetStrafeBonus = 0f;

        targetRetreatAfterAttackBonus = 0f;
        targetCounterImpulseBonus = 0f;

        targetAggressionBonus = 0f;
        targetFearBonus = 0f;
        targetCuriosityBonus = 0f;
        targetPatienceBonus = 0f;

        SetCurrentBonuses(0f);

        if (showAdviceLog)
        {
            Debug.Log("已清除建议影响。");
        }
    }

    public void ApplyHitAndRunAdvice()
    {
        ApplyAdvice(
            "打一下就撤",
            "蓝兽会更愿意短促出手，命中后拉开距离，而不是一直硬拼。",
            0.65f,
            0.75f,
            0.8f,
            -0.35f,
            0.45f,
            1.05f,
            -0.2f,
            0.08f,
            0.18f,
            0.1f,
            0.05f
        );
    }

    public void ApplyAggressiveAdvice()
    {
        ApplyAdvice(
            "主动进攻",
            "蓝兽会更勇敢，更愿意靠近和攻击，但仍会根据血量和敌人压力判断。",
            0.9f,
            1.2f,
            -0.45f,
            -0.35f,
            -0.15f,
            -0.15f,
            0.2f,
            0.35f,
            -0.2f,
            -0.1f,
            -0.15f
        );
    }

    public void ApplyObserveAdvice()
    {
        ApplyAdvice(
            "先观察",
            "蓝兽会更愿意绕着对手周旋，边移动边观察，等待更合适的进攻时机。",
            0.35f,
            -0.2f,
            0.05f,
            0.35f,
            2.1f,
            0.12f,
            -0.2f,
            -0.15f,
            0.05f,
            0.9f,
            0.45f
        );
    }

    public void ApplySurviveAdvice()
    {
        ApplyAdvice(
            "保命后退",
            "蓝兽会更重视危险和距离，优先避免被压制，但不会只逃跑。",
            0.05f,
            -0.35f,
            1.8f,
            0.25f,
            0.85f,
            0.25f,
            -0.35f,
            -0.25f,
            0.8f,
            0.2f,
            0.35f
        );
    }

    public void ApplyCustomAdvice(
        string playerText,
        float approach,
        float attack,
        float retreat,
        float idle,
        float strafe,
        float retreatAfterAttack,
        float counterImpulse,
        float aggression,
        float fear,
        float curiosity,
        float patience
    )
    {
        string cleanText = string.IsNullOrWhiteSpace(playerText) ? "未命名建议" : playerText.Trim();

        ApplyAdvice(
            "自定义建议：" + cleanText,
            "系统根据玩家自然语言生成混合行为倾向。",
            approach,
            attack,
            retreat,
            idle,
            strafe,
            retreatAfterAttack,
            counterImpulse,
            aggression,
            fear,
            curiosity,
            patience
        );
    }

    public void ApplyLLMAdvice(string playerText, LLMAdviceData data)
    {
        if (data == null)
        {
            return;
        }

        string cleanText = string.IsNullOrWhiteSpace(playerText) ? "未命名建议" : playerText.Trim();
        string strategyName = string.IsNullOrWhiteSpace(data.strategyName) ? "临场战术" : data.strategyName.Trim();

        actionSequence = data.actionSequence == null ? new LLMActionStep[0] : data.actionSequence;
        ruleChanges = data.ruleChanges == null ? new LLMRuleChange[0] : data.ruleChanges;

        ApplyAdvice(
            "LLM建议：" + strategyName,
            BuildLLMExplanation(cleanText, data),
            data.approach,
            data.attack,
            data.retreat,
            data.idle,
            data.strafe,
            data.retreatAfterAttack,
            data.counterImpulse,
            data.aggression,
            data.fear,
            data.curiosity,
            data.patience
        );
    }

    string BuildLLMExplanation(string playerText, LLMAdviceData data)
    {
        string intention = string.IsNullOrWhiteSpace(data.intention) ? "根据玩家建议调整战术白板。" : data.intention.Trim();
        string explanationText = string.IsNullOrWhiteSpace(data.explanation) ? "LLM 已生成战术白板。" : data.explanation.Trim();
        string memory = string.IsNullOrWhiteSpace(data.memoryUpdate) ? "本场建议已被记录。" : data.memoryUpdate.Trim();

        return
            "玩家原话：" + playerText +
            " | 战术意图：" + intention +
            " | 动作序列：" + BuildActionPlanText(data) +
            " | 规则修改：" + BuildRuleChangeText(data) +
            " | 系统理解：" + explanationText +
            " | 记忆：" + memory;
    }

    string BuildActionPlanText(LLMAdviceData data)
    {
        if (data == null || data.actionSequence == null || data.actionSequence.Length == 0)
        {
            return "无";
        }

        string result = "";

        for (int i = 0; i < data.actionSequence.Length; i++)
        {
            LLMActionStep step = data.actionSequence[i];

            if (step == null || string.IsNullOrWhiteSpace(step.action))
            {
                continue;
            }

            if (result.Length > 0)
            {
                result += " -> ";
            }

            result += step.action;
        }

        return result.Length == 0 ? "无" : result;
    }

    string BuildRuleChangeText(LLMAdviceData data)
    {
        if (data == null || data.ruleChanges == null || data.ruleChanges.Length == 0)
        {
            return "无";
        }

        string result = "";

        for (int i = 0; i < data.ruleChanges.Length; i++)
        {
            LLMRuleChange rule = data.ruleChanges[i];

            if (rule == null || string.IsNullOrWhiteSpace(rule.rule))
            {
                continue;
            }

            if (result.Length > 0)
            {
                result += "；";
            }

            result += rule.rule + "=" + rule.change;
        }

        return result.Length == 0 ? "无" : result;
    }

    void ApplyAdvice(
        string newAdviceName,
        string newExplanation,
        float approach,
        float attack,
        float retreat,
        float idle,
        float strafe,
        float retreatAfterAttack,
        float counterImpulse,
        float aggression,
        float fear,
        float curiosity,
        float patience
    )
    {
        adviceName = newAdviceName;
        explanation = newExplanation;
        remainingTime = adviceDuration;

        targetApproachBonus = approach;
        targetAttackBonus = attack;
        targetRetreatBonus = retreat;
        targetIdleBonus = idle;
        targetStrafeBonus = strafe;

        targetRetreatAfterAttackBonus = retreatAfterAttack;
        targetCounterImpulseBonus = counterImpulse;

        targetAggressionBonus = aggression;
        targetFearBonus = fear;
        targetCuriosityBonus = curiosity;
        targetPatienceBonus = patience;

        SetCurrentBonuses(adviceStrength);

        if (showAdviceLog)
        {
            Debug.Log("建议生效：" + adviceName + " - " + explanation);
        }
    }

    void SetCurrentBonuses(float influence)
    {
        approachWeightBonus = targetApproachBonus * influence;
        attackWeightBonus = targetAttackBonus * influence;
        retreatWeightBonus = targetRetreatBonus * influence;
        idleWeightBonus = targetIdleBonus * influence;
        strafeWeightBonus = targetStrafeBonus * influence;

        retreatAfterAttackBonus = targetRetreatAfterAttackBonus * influence;
        counterImpulseBonus = targetCounterImpulseBonus * influence;

        aggressionBonus = targetAggressionBonus * influence;
        fearBonus = targetFearBonus * influence;
        curiosityBonus = targetCuriosityBonus * influence;
        patienceBonus = targetPatienceBonus * influence;
    }
}
