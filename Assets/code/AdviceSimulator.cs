using UnityEngine;

public class AdviceSimulator : MonoBehaviour
{
    private AdviceEffect adviceEffect;

    void Start()
    {
        adviceEffect = GetComponent<AdviceEffect>();
    }

    public bool TryApplyAdviceByKey()
    {
        if (adviceEffect == null)
        {
            return false;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            adviceEffect.ApplyHitAndRunAdvice();
            return true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            adviceEffect.ApplyAggressiveAdvice();
            return true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            adviceEffect.ApplyObserveAdvice();
            return true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            adviceEffect.ApplySurviveAdvice();
            return true;
        }

        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            adviceEffect.ClearAdvice();
            return true;
        }

        return false;
    }

    public bool TryApplyAdviceByText(string adviceText)
    {
        if (adviceEffect == null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(adviceText))
        {
            Debug.Log("建议文本为空，请先输入一句建议。");
            return false;
        }

        string text = adviceText.Trim().ToLower();

        float approach = 0f;
        float attack = 0f;
        float retreat = 0f;
        float idle = 0f;
        float strafe = 0f;
        float retreatAfterAttack = 0f;
        float counterImpulse = 0f;
        float aggression = 0f;
        float fear = 0f;
        float curiosity = 0f;
        float patience = 0f;

        bool hasShortAttackIntent = false;
        bool hasAvoidHardTradeIntent = false;
        bool hasBaitIntent = false;
        bool hasThreatIntent = false;
        int matchedGroups = 0;

        if (ContainsAny(text,
            "打一下", "打一口", "咬一口", "咬一下", "咬完", "打完", "偷一下", "偷一口",
            "蹭一下", "蹭一口", "摸一下", "摸一口", "点一下", "碰一下"))
        {
            hasShortAttackIntent = true;
            approach += 0.45f;
            attack += 0.55f;
            retreat += 0.25f;
            retreatAfterAttack += 0.85f;
            aggression += 0.08f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "跑", "撤", "拉开", "后退", "退开", "撤开", "保持距离", "别贴太近",
            "拉距离", "拉扯", "风筝", "打完就跑", "打完就走", "咬完就跑", "咬完就撤"))
        {
            retreat += 0.65f;
            retreatAfterAttack += 0.55f;
            strafe += 0.25f;
            fear += 0.12f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "别头铁", "不要头铁", "别硬拼", "不要硬拼", "别硬刚", "不要硬刚",
            "别硬接", "不要硬接", "别上头", "不要上头", "别莽", "不要莽",
            "别乱冲", "不要乱冲", "别送", "稳一点", "冷静点", "别换血", "少换血"))
        {
            hasAvoidHardTradeIntent = true;
            attack -= 0.08f;
            aggression -= 0.28f;
            retreat += 0.35f;
            strafe += 0.25f;
            patience += 0.35f;
            counterImpulse -= 0.22f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "它太凶", "它太猛", "它太强", "太凶了", "太猛了", "太强了",
            "打不过", "压不过", "正面打不过", "不好打", "很危险", "对面很凶", "对手很强"))
        {
            hasThreatIntent = true;
            attack -= 0.18f;
            retreat += 0.5f;
            strafe += 0.65f;
            idle += 0.15f;
            fear += 0.5f;
            patience += 0.3f;
            aggression -= 0.2f;
            counterImpulse -= 0.15f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "别正面", "不要正面", "别正面接", "不要正面接", "别接招",
            "避开正面", "躲开正面", "绕后", "从侧面", "打侧面", "打背后", "找侧面"))
        {
            attack -= 0.08f;
            retreat += 0.25f;
            strafe += 1.0f;
            curiosity += 0.35f;
            patience += 0.3f;
            counterImpulse -= 0.12f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "主动", "进攻", "压上", "冲", "上去", "追", "勇敢", "压制",
            "追着打", "咬住", "别让它跑", "狠狠干", "凶一点"))
        {
            approach += 0.65f;
            attack += 0.9f;
            aggression += 0.35f;
            retreat -= 0.2f;
            idle -= 0.25f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "猛攻", "强攻", "全力打", "直接打", "一口气", "别停", "压死它"))
        {
            approach += 0.8f;
            attack += 1.0f;
            aggression += 0.45f;
            retreat -= 0.35f;
            strafe -= 0.1f;
            idle -= 0.35f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "观察", "看看", "看清", "判断", "等机会", "找机会", "找破绽",
            "先别急", "等它出手", "等破绽", "抓机会", "找空档", "等空档"))
        {
            idle += 0.3f;
            strafe += 0.9f;
            attack -= 0.08f;
            curiosity += 0.5f;
            patience += 0.4f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "骗", "骗它", "骗招", "骗一下", "骗它出手", "引它", "引出来",
            "勾引", "佯攻", "假装", "假动作"))
        {
            hasBaitIntent = true;
            approach += 0.32f;
            attack += 0.32f;
            retreatAfterAttack += 0.5f;
            retreat += 0.25f;
            strafe += 0.65f;
            curiosity += 0.45f;
            patience += 0.25f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "绕", "绕着", "绕圈", "侧绕", "侧面", "背后", "移动", "走位",
            "试探", "转圈", "围着", "别站着"))
        {
            strafe += 1.0f;
            curiosity += 0.35f;
            approach += 0.12f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "消耗", "磨它", "耗它", "慢慢打", "慢慢磨", "拉扯它",
            "打一套就走", "打一波就走", "打一波就跑"))
        {
            attack += 0.35f;
            retreat += 0.55f;
            retreatAfterAttack += 0.75f;
            strafe += 0.45f;
            patience += 0.35f;
            aggression -= 0.05f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "保命", "安全", "躲", "躲开", "别受伤", "少挨打", "活下来",
            "防守", "小心", "别被打", "别被咬", "别掉血", "少掉血"))
        {
            retreat += 0.85f;
            strafe += 0.45f;
            idle += 0.2f;
            attack -= 0.2f;
            fear += 0.45f;
            patience += 0.3f;
            counterImpulse -= 0.18f;
            matchedGroups++;
        }

        if (ContainsAny(text,
            "反击", "被打就还手", "挨打就咬", "还击", "它打你就打回去", "被咬就咬回去"))
        {
            counterImpulse += 0.45f;
            attack += 0.3f;
            aggression += 0.22f;
            matchedGroups++;
        }

        if (hasShortAttackIntent && (hasAvoidHardTradeIntent || hasBaitIntent || hasThreatIntent))
        {
            attack += 0.32f;
            approach += 0.2f;
            retreatAfterAttack += 0.35f;
            idle -= 0.1f;
            Debug.Log("组合理解：这句话不是让蓝兽少打，而是让它短促出手后拉开。");
        }

        if (matchedGroups == 0)
        {
            idle += 0.25f;
            strafe += 0.5f;
            curiosity += 0.35f;
            patience += 0.25f;
            matchedGroups = 1;
            Debug.Log("文本解析：没有明显关键词，使用温和观察倾向。");
        }

        approach = Mathf.Clamp(approach, -0.8f, 1.2f);
        attack = Mathf.Clamp(attack, -0.6f, 1.4f);
        retreat = Mathf.Clamp(retreat, -0.7f, 2.1f);
        idle = Mathf.Clamp(idle, -0.6f, 0.9f);
        strafe = Mathf.Clamp(strafe, -0.4f, 2.2f);
        retreatAfterAttack = Mathf.Clamp(retreatAfterAttack, -0.4f, 1.2f);
        counterImpulse = Mathf.Clamp(counterImpulse, -0.5f, 0.6f);
        aggression = Mathf.Clamp(aggression, -0.5f, 0.7f);
        fear = Mathf.Clamp(fear, -0.4f, 0.9f);
        curiosity = Mathf.Clamp(curiosity, -0.2f, 1.0f);
        patience = Mathf.Clamp(patience, -0.4f, 0.8f);

        adviceEffect.ApplyCustomAdvice(
            adviceText,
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

        Debug.Log("文本混合解析完成：命中倾向组数量 " + matchedGroups);
        return true;
    }

    bool ContainsAny(string text, params string[] keywords)
    {
        for (int i = 0; i < keywords.Length; i++)
        {
            if (text.Contains(keywords[i]))
            {
                return true;
            }
        }

        return false;
    }
}
