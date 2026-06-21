using System.Collections;
using System.Reflection;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    public Transform blueBeast;
    public Transform redBeast;

    public float introBattleMaxTime = 8f;
    public float introBattleLowHealthThreshold = 60f;
    public string testAdviceText = "别硬拼，打一下就撤";

    [Header("First Battle Balance")]
    public bool makeFirstBattleHarder = true;
    public float firstBattleBlueDamageMultiplier = 0.55f;
    public float firstBattleRedDamageMultiplier = 1.35f;

    [Header("LLM")]
    public bool useLLMAdvice = true;
    public bool fallbackToLocalParser = true;

    [Header("Console")]
    public bool showFlowLogs = false;
    public bool showAdviceMenuLogs = false;
    public bool showCompareReport = true;

    private Vector3 blueStartPosition;
    private Vector3 redStartPosition;
    private Quaternion blueStartRotation;
    private Quaternion redStartRotation;

    private BeastHealth blueHealth;
    private BeastHealth redHealth;
    private BeastBrain blueBrain;
    private BeastBrain redBrain;
    private MonoBehaviour legacyRedBrain;
    private TrainingReward blueReward;
    private TrainingStats blueStats;
    private AdviceSimulator adviceSimulator;
    private AdviceEffect adviceEffect;
    private LLMAdviceClient llmAdviceClient;

    private bool originalBattleTuningCaptured = false;
    private float originalBlueAttackDamage = 10f;
    private float originalRedAttackDamage = 8f;

    private bool waitingForAdvice = false;
    private bool requestingLLM = false;
    private bool battleFinished = false;
    private bool secondWindowCaptured = false;

    private int battleRound = 1;
    private float battleTimer = 0f;
    private string lastPlayerAdviceText = "无建议";

    private BattleSnapshot firstWindowSnapshot;
    private BattleSnapshot secondWindowSnapshot;
    private BattleSnapshot finalSnapshot;

    public bool IsWaitingForAdvice
    {
        get { return waitingForAdvice && !requestingLLM; }
    }

    public string GetBattleStatusText()
    {
        if (requestingLLM)
        {
            return "正在理解你的建议...";
        }

        if (waitingForAdvice)
        {
            return "等待建议：输入一句话帮助蓝兽重新挑战";
        }

        if (battleFinished && battleRound >= 2)
        {
            return "挑战结束：查看本轮建议带来的变化";
        }

        if (battleRound == 1)
        {
            return "第一场：蓝兽正在独自挑战";
        }

        return "第二场：蓝兽带着你的建议重新挑战";
    }

    void Start()
    {
        if (blueBeast == null || redBeast == null)
        {
            Debug.LogError("BattleManager 缺少 BlueBeast 或 RedBeast");
            return;
        }

        blueStartPosition = blueBeast.position;
        redStartPosition = redBeast.position;
        blueStartRotation = blueBeast.rotation;
        redStartRotation = redBeast.rotation;

        blueHealth = blueBeast.GetComponent<BeastHealth>();
        redHealth = redBeast.GetComponent<BeastHealth>();
        blueBrain = blueBeast.GetComponent<BeastBrain>();
        redBrain = redBeast.GetComponent<BeastBrain>();
        legacyRedBrain = redBrain == null ? redBeast.GetComponent("EnemyBeastBrain") as MonoBehaviour : null;
        blueReward = blueBeast.GetComponent<TrainingReward>();
        blueStats = blueBeast.GetComponent<TrainingStats>();
        adviceSimulator = blueBeast.GetComponent<AdviceSimulator>();
        adviceEffect = blueBeast.GetComponent<AdviceEffect>();
        llmAdviceClient = GetComponent<LLMAdviceClient>();

        CaptureOriginalBattleTuning();
        ApplyBattleRoundTuning();
        SetBattleScriptsActive(true);
        LogFlow("第 1 场开始：蓝兽先不带建议主动挑战。");
    }

    void Update()
    {
        if (blueBeast == null || redBeast == null)
        {
            return;
        }

        if (waitingForAdvice)
        {
            CheckAdviceInput();
            return;
        }

        if (battleFinished)
        {
            return;
        }

        battleTimer += Time.deltaTime;

        if (battleRound >= 2 && !secondWindowCaptured && battleTimer >= introBattleMaxTime)
        {
            secondWindowSnapshot = CreateCurrentSnapshot(battleTimer);
            secondWindowCaptured = true;
            LogFlow("已记录建议后的同时间窗口数据，战斗继续进行。");
        }

        CheckBattleResult();
    }

    void CheckBattleResult()
    {
        if (battleRound == 1)
        {
            CheckIntroBattleResult();
            return;
        }

        if (blueHealth != null && blueHealth.isDead)
        {
            FinishBattleAsLoss("蓝兽被击败。");
            return;
        }

        if (redHealth != null && redHealth.isDead)
        {
            FinishBattleAsWin("蓝兽击败了对手。");
        }
    }

    void CheckIntroBattleResult()
    {
        if (blueHealth != null && blueHealth.currentHealth <= introBattleLowHealthThreshold)
        {
            firstWindowSnapshot = CreateCurrentSnapshot(battleTimer);
            FinishFirstBattle("蓝兽明显撑不住了，需要你的建议。");
            return;
        }

        if (battleTimer >= introBattleMaxTime)
        {
            firstWindowSnapshot = CreateCurrentSnapshot(battleTimer);
            FinishFirstBattle("第一次交锋结束，蓝兽需要你的建议。");
        }
    }

    void FinishFirstBattle(string reason)
    {
        if (battleFinished)
        {
            return;
        }

        battleFinished = true;
        waitingForAdvice = true;
        SetBattleScriptsActive(false);

        LogFlow(reason);

        if (showAdviceMenuLogs)
        {
            Debug.Log("请在游戏画面的建议输入框里输入一句话，也可以按 1/2/3/4 快速测试：");
            Debug.Log("1：打一下就撤");
            Debug.Log("2：主动进攻");
            Debug.Log("3：先观察");
            Debug.Log("4：保命后退");
        }
    }

    void CheckAdviceInput()
    {
        if (requestingLLM)
        {
            return;
        }

        if (adviceSimulator == null)
        {
            Debug.LogError("BlueBeast 缺少 AdviceSimulator");
            return;
        }

        bool hasAdvice = false;

        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            lastPlayerAdviceText = "快捷建议 1：打一下就撤";
            hasAdvice = adviceSimulator.TryApplyAdviceByKey();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            lastPlayerAdviceText = "快捷建议 2：主动进攻";
            hasAdvice = adviceSimulator.TryApplyAdviceByKey();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            lastPlayerAdviceText = "快捷建议 3：先观察";
            hasAdvice = adviceSimulator.TryApplyAdviceByKey();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            lastPlayerAdviceText = "快捷建议 4：保命后退";
            hasAdvice = adviceSimulator.TryApplyAdviceByKey();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            lastPlayerAdviceText = "快捷建议 0：清除建议";
            hasAdvice = adviceSimulator.TryApplyAdviceByKey();
        }

        if (!hasAdvice && Input.GetKeyDown(KeyCode.Return))
        {
            SubmitAdviceFromText(testAdviceText);
            return;
        }

        if (!hasAdvice && Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            SubmitAdviceFromText(testAdviceText);
            return;
        }

        if (hasAdvice)
        {
            RestartBattleWithAdvice();
        }
    }

    public void SubmitAdviceFromText(string adviceText)
    {
        if (!waitingForAdvice)
        {
            LogFlow("现在还不是建议阶段，暂时不能提交建议。");
            return;
        }

        if (requestingLLM)
        {
            LogFlow("正在等待 LLM 返回，请稍等。");
            return;
        }

        lastPlayerAdviceText = string.IsNullOrWhiteSpace(adviceText) ? "空建议" : adviceText.Trim();

        if (useLLMAdvice && llmAdviceClient != null)
        {
            StartCoroutine(ApplyAdviceByLLM(lastPlayerAdviceText));
            return;
        }

        ApplyAdviceByLocalParser(lastPlayerAdviceText);
    }

    IEnumerator ApplyAdviceByLLM(string adviceText)
    {
        requestingLLM = true;
        LogFlow("正在用 LLM 理解玩家建议：" + adviceText);

        bool finished = false;
        bool success = false;
        LLMAdviceData adviceData = null;
        string message = "";

        yield return llmAdviceClient.RequestAdvice(adviceText, (requestSuccess, data, requestMessage) =>
        {
            success = requestSuccess;
            adviceData = data;
            message = requestMessage;
            finished = true;
        });

        while (!finished)
        {
            yield return null;
        }

        requestingLLM = false;

        if (success && adviceData != null && adviceEffect != null)
        {
            LogFlow(message);
            adviceEffect.ApplyLLMAdvice(adviceText, adviceData);
            llmAdviceClient.RecordAdoptedAdvice(adviceEffect.adviceName, adviceEffect.explanation, adviceData);
            RestartBattleWithAdvice();
            yield break;
        }

        Debug.LogWarning("LLM 建议解析失败：" + message);

        if (fallbackToLocalParser)
        {
            Debug.LogWarning("改用本地关键词解析兜底。");
            ApplyAdviceByLocalParser(adviceText);
        }
    }

    void ApplyAdviceByLocalParser(string adviceText)
    {
        if (adviceSimulator == null)
        {
            Debug.LogError("BlueBeast 缺少 AdviceSimulator");
            return;
        }

        bool hasAdvice = adviceSimulator.TryApplyAdviceByText(adviceText);

        if (hasAdvice)
        {
            RestartBattleWithAdvice();
        }
    }

    void RestartBattleWithAdvice()
    {
        battleRound++;
        battleTimer = 0f;
        waitingForAdvice = false;
        battleFinished = false;
        secondWindowCaptured = false;
        requestingLLM = false;

        ResetBeast(blueBeast, blueStartPosition, blueStartRotation);
        ResetBeast(redBeast, redStartPosition, redStartRotation);

        if (blueHealth != null)
        {
            blueHealth.ResetHealth();
        }

        if (redHealth != null)
        {
            redHealth.ResetHealth();
        }

        if (blueReward != null)
        {
            blueReward.ResetReward();
        }

        if (blueStats != null)
        {
            blueStats.ResetStats();
        }

        if (blueBrain != null)
        {
            blueBrain.RestartBattle();
        }

        if (redBrain != null)
        {
            redBrain.RestartBattle();
        }
        else if (legacyRedBrain != null)
        {
            InvokeRestartBattle(legacyRedBrain);
        }

        ApplyBattleRoundTuning();
        SetBattleScriptsActive(true);

        LogFlow("第 " + battleRound + " 场开始：蓝兽带着建议重新挑战。");
        LogFlow("玩家原话：" + lastPlayerAdviceText);
    }

    void CaptureOriginalBattleTuning()
    {
        if (originalBattleTuningCaptured)
        {
            return;
        }

        if (blueBrain != null)
        {
            originalBlueAttackDamage = blueBrain.attackDamage;
        }

        originalRedAttackDamage = GetFloatMember(redBrain, "attackDamage", originalRedAttackDamage);
        originalBattleTuningCaptured = true;
    }

    void ApplyBattleRoundTuning()
    {
        CaptureOriginalBattleTuning();

        if (blueBrain != null)
        {
            blueBrain.attackDamage = originalBlueAttackDamage;
        }

        SetFloatMember(redBrain, "attackDamage", originalRedAttackDamage);

        if (!makeFirstBattleHarder || battleRound != 1)
        {
            return;
        }

        if (blueBrain != null)
        {
            blueBrain.attackDamage = originalBlueAttackDamage * firstBattleBlueDamageMultiplier;
        }

        SetFloatMember(redBrain, "attackDamage", originalRedAttackDamage * firstBattleRedDamageMultiplier);
    }

    void FinishBattleAsLoss(string reason)
    {
        if (battleFinished)
        {
            return;
        }

        battleFinished = true;
        SetBattleScriptsActive(false);

        if (battleRound >= 2 && !secondWindowCaptured)
        {
            secondWindowSnapshot = CreateCurrentSnapshot(battleTimer);
            secondWindowCaptured = true;
        }

        finalSnapshot = CreateCurrentSnapshot(battleTimer);

        LogFlow(reason);
        PrintBattleCompare();
    }

    void FinishBattleAsWin(string reason)
    {
        if (battleFinished)
        {
            return;
        }

        battleFinished = true;
        SetBattleScriptsActive(false);

        if (!secondWindowCaptured)
        {
            secondWindowSnapshot = CreateCurrentSnapshot(battleTimer);
            secondWindowCaptured = true;
        }

        finalSnapshot = CreateCurrentSnapshot(battleTimer);

        LogFlow(reason);
        PrintBattleCompare();
    }

    BattleSnapshot CreateCurrentSnapshot(float elapsedTime)
    {
        if (blueStats == null)
        {
            return null;
        }

        float totalReward = 0f;
        if (blueReward != null)
        {
            totalReward = blueReward.totalReward;
        }

        float remainingHealth = 0f;
        if (blueHealth != null)
        {
            remainingHealth = blueHealth.currentHealth;
        }

        BattleSnapshot snapshot = blueStats.CreateSnapshot(totalReward, remainingHealth);
        snapshot.elapsedTime = elapsedTime;
        snapshot.attackRate = CalculateAttackRate(snapshot.attackCount, elapsedTime);

        if (blueBrain != null)
        {
            snapshot.pressure = blueBrain.pressure;
            snapshot.courage = blueBrain.courage;
            snapshot.alertness = blueBrain.alertness;
        }

        return snapshot;
    }

    void PrintBattleCompare()
    {
        if (!showCompareReport)
        {
            return;
        }

        if (firstWindowSnapshot == null || secondWindowSnapshot == null || finalSnapshot == null)
        {
            Debug.Log("对比数据不足，无法生成报告。");
            return;
        }

        string adviceName = "无建议";
        string adviceExplanation = "无";
        if (adviceEffect != null)
        {
            adviceName = adviceEffect.adviceName;
            adviceExplanation = adviceEffect.explanation;
        }

        Debug.Log("===== 同时间窗口对比报告 =====");
        Debug.Log("玩家原话：" + lastPlayerAdviceText);
        Debug.Log("系统记录：" + adviceName);
        Debug.Log("系统理解：" + adviceExplanation);
        Debug.Log("对比窗口：" + introBattleMaxTime + " 秒");

        Debug.Log("第一场窗口：胜利=" + firstWindowSnapshot.defeatedTarget +
                  "，时间=" + FormatOneDecimal(firstWindowSnapshot.elapsedTime) + "秒" +
                  "，内在=" + FormatMind(firstWindowSnapshot) +
                  "，剩余血量=" + firstWindowSnapshot.remainingHealth +
                  "，攻击=" + firstWindowSnapshot.attackCount +
                  "，攻击节奏=" + FormatTwoDecimal(firstWindowSnapshot.attackRate) + "/秒" +
                  "，被击中=" + firstWindowSnapshot.hitTakenCount +
                  "，后退=" + firstWindowSnapshot.retreatCount +
                  "，攻击后后退=" + firstWindowSnapshot.attackThenRetreatCount +
                  "，观察=" + firstWindowSnapshot.idleCount +
                  "，侧绕=" + firstWindowSnapshot.strafeCount +
                  "，周旋=" + firstWindowSnapshot.feintCount +
                  "，总奖励=" + firstWindowSnapshot.totalReward);

        Debug.Log("建议后窗口：胜利=" + secondWindowSnapshot.defeatedTarget +
                  "，时间=" + FormatOneDecimal(secondWindowSnapshot.elapsedTime) + "秒" +
                  "，内在=" + FormatMind(secondWindowSnapshot) +
                  "，剩余血量=" + secondWindowSnapshot.remainingHealth +
                  "，攻击=" + secondWindowSnapshot.attackCount +
                  "，攻击节奏=" + FormatTwoDecimal(secondWindowSnapshot.attackRate) + "/秒" +
                  "，被击中=" + secondWindowSnapshot.hitTakenCount +
                  "，后退=" + secondWindowSnapshot.retreatCount +
                  "，攻击后后退=" + secondWindowSnapshot.attackThenRetreatCount +
                  "，观察=" + secondWindowSnapshot.idleCount +
                  "，侧绕=" + secondWindowSnapshot.strafeCount +
                  "，周旋=" + secondWindowSnapshot.feintCount +
                  "，总奖励=" + secondWindowSnapshot.totalReward);

        Debug.Log("窗口变化：剩余血量 " + FormatDelta(secondWindowSnapshot.remainingHealth - firstWindowSnapshot.remainingHealth) +
                  "，压力 " + FormatDeltaTwoDecimal(secondWindowSnapshot.pressure - firstWindowSnapshot.pressure) +
                  "，勇气 " + FormatDeltaTwoDecimal(secondWindowSnapshot.courage - firstWindowSnapshot.courage) +
                  "，警觉 " + FormatDeltaTwoDecimal(secondWindowSnapshot.alertness - firstWindowSnapshot.alertness) +
                  "，攻击 " + FormatDelta(secondWindowSnapshot.attackCount - firstWindowSnapshot.attackCount) +
                  "，攻击节奏 " + FormatDeltaTwoDecimal(secondWindowSnapshot.attackRate - firstWindowSnapshot.attackRate) + "/秒" +
                  "，被击中 " + FormatDelta(secondWindowSnapshot.hitTakenCount - firstWindowSnapshot.hitTakenCount) +
                  "，后退 " + FormatDelta(secondWindowSnapshot.retreatCount - firstWindowSnapshot.retreatCount) +
                  "，攻击后后退 " + FormatDelta(secondWindowSnapshot.attackThenRetreatCount - firstWindowSnapshot.attackThenRetreatCount) +
                  "，观察 " + FormatDelta(secondWindowSnapshot.idleCount - firstWindowSnapshot.idleCount) +
                  "，侧绕 " + FormatDelta(secondWindowSnapshot.strafeCount - firstWindowSnapshot.strafeCount) +
                  "，周旋 " + FormatDelta(secondWindowSnapshot.feintCount - firstWindowSnapshot.feintCount) +
                  "，总奖励 " + FormatDelta(secondWindowSnapshot.totalReward - firstWindowSnapshot.totalReward));

        Debug.Log("===== 第二场最终结果 =====");
        Debug.Log("最终胜利=" + finalSnapshot.defeatedTarget +
                  "，最终战斗时长=" + FormatOneDecimal(finalSnapshot.elapsedTime) + "秒" +
                  "，最终内在=" + FormatMind(finalSnapshot) +
                  "，最终剩余血量=" + finalSnapshot.remainingHealth +
                  "，最终攻击=" + finalSnapshot.attackCount +
                  "，最终攻击节奏=" + FormatTwoDecimal(finalSnapshot.attackRate) + "/秒" +
                  "，最终被击中=" + finalSnapshot.hitTakenCount +
                  "，最终后退=" + finalSnapshot.retreatCount +
                  "，最终攻击后后退=" + finalSnapshot.attackThenRetreatCount +
                  "，最终观察=" + finalSnapshot.idleCount +
                  "，最终侧绕=" + finalSnapshot.strafeCount +
                  "，最终周旋=" + finalSnapshot.feintCount +
                  "，最终总奖励=" + finalSnapshot.totalReward);
        Debug.Log("============================");
    }

    string FormatDelta(float value)
    {
        if (value > 0)
        {
            return "+" + value;
        }

        return value.ToString();
    }

    float CalculateAttackRate(int attackCount, float elapsedTime)
    {
        if (elapsedTime <= 0.01f)
        {
            return 0f;
        }

        return attackCount / elapsedTime;
    }

    string FormatOneDecimal(float value)
    {
        return value.ToString("0.0");
    }

    string FormatTwoDecimal(float value)
    {
        return value.ToString("0.00");
    }

    string FormatDeltaTwoDecimal(float value)
    {
        if (value > 0f)
        {
            return "+" + value.ToString("0.00");
        }

        return value.ToString("0.00");
    }

    string FormatMind(BattleSnapshot snapshot)
    {
        return "压力" + FormatTwoDecimal(snapshot.pressure) +
               "/勇气" + FormatTwoDecimal(snapshot.courage) +
               "/警觉" + FormatTwoDecimal(snapshot.alertness);
    }

    void SetBattleScriptsActive(bool active)
    {
        if (blueBrain != null)
        {
            blueBrain.enabled = active;
        }

        if (redBrain != null)
        {
            redBrain.enabled = active;
        }
        else if (legacyRedBrain != null)
        {
            legacyRedBrain.enabled = active;
        }
    }

    void ResetBeast(Transform beast, Vector3 position, Quaternion rotation)
    {
        beast.position = position;
        beast.rotation = rotation;
    }

    void LogFlow(string message)
    {
        if (showFlowLogs)
        {
            Debug.Log(message);
        }
    }

    float GetFloatMember(object source, string memberName, float fallback)
    {
        if (source == null)
        {
            return fallback;
        }

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        System.Type type = source.GetType();

        FieldInfo field = type.GetField(memberName, flags);

        if (field != null)
        {
            object value = field.GetValue(source);

            if (value is float floatValue)
            {
                return floatValue;
            }

            if (value is int intValue)
            {
                return intValue;
            }
        }

        PropertyInfo property = type.GetProperty(memberName, flags);

        if (property != null)
        {
            object value = property.GetValue(source, null);

            if (value is float floatValue)
            {
                return floatValue;
            }

            if (value is int intValue)
            {
                return intValue;
            }
        }

        return fallback;
    }

    void SetFloatMember(object source, string memberName, float value)
    {
        if (source == null)
        {
            return;
        }

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        System.Type type = source.GetType();

        FieldInfo field = type.GetField(memberName, flags);

        if (field != null)
        {
            field.SetValue(source, value);
            return;
        }

        PropertyInfo property = type.GetProperty(memberName, flags);

        if (property != null && property.CanWrite)
        {
            property.SetValue(source, value, null);
        }
    }

    void InvokeRestartBattle(object source)
    {
        if (source == null)
        {
            return;
        }

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        MethodInfo method = source.GetType().GetMethod("RestartBattle", flags);

        if (method != null)
        {
            method.Invoke(source, null);
        }
    }
}
