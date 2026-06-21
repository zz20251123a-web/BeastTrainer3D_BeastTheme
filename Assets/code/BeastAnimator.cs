using System.Reflection;
using UnityEngine;

public class BeastAnimator : MonoBehaviour
{
    [Header("References")]
    public BeastBrain brain;
    public MonoBehaviour actionSource;
    public Animator animator;

    [Header("Visual Facing")]
    public bool lockVisualFacingToTarget = true;
    public float modelYawOffset = 0f;

    [Header("Animator State Names")]
    public string idleState = "Idle";
    public string moveState = "Move";
    public string attackState = "Attack";
    public string[] randomAttackStates = new string[] { "Attack1", "Attack2", "Attack3" };
    public string hitState = "Hit";
    public string knockdownState = "Knockdown";
    public string retreatState = "Retreat";
    public string strafeState = "Strafe";
    public string feintState = "Feint";

    [Header("Fallback")]
    public bool useFallbackState = true;
    public string fallbackState = "Attack";

    [Header("Blend")]
    public float crossFadeTime = 0.12f;
    public float minStateDuration = 0.25f;
    public string baseLayerName = "Base Layer";

    [Header("Animation Speed")]
    public float idleAnimationSpeed = 1f;
    public float moveAnimationSpeed = 1f;
    public float attackAnimationSpeed = 1f;
    public float fallbackAnimationSpeed = 1f;

    [Header("Attack Visual")]
    public float attackVisualHoldTime = 0.22f;
    public float feintVisualHoldTime = 0.18f;
    public float hitVisualHoldTime = 0.65f;
    public float minHitReactionInterval = 0.35f;

    [Header("Hit Flash")]
    public bool useHitFlash = true;
    public Color hitFlashColor = Color.white;
    [Range(0f, 1f)]
    public float hitFlashStrength = 0.35f;
    public float hitFlashDuration = 0.12f;

    [Header("Debug")]
    public bool showAnimationEventDebug = true;

    private string lastRequestedState = "";
    private float stateTimer = 0f;
    private float attackVisualTimer = 0f;
    private float feintVisualTimer = 0f;
    private float hitVisualTimer = 0f;
    private float hitReactionCooldown = 0f;
    private float hitFlashTimer = 0f;
    private Renderer[] flashRenderers;
    private MaterialPropertyBlock flashPropertyBlock;
    private Color[] originalRendererColors;
    private Color[] originalRendererBaseColors;
    private string activeAttackState = "";
    private bool wasRecentlyAttacked = false;
    private bool isKnockedDown = false;

    void Reset()
    {
        animator = GetComponent<Animator>();
        brain = GetComponentInParent<BeastBrain>();
        actionSource = GetActionSource();
    }

    void Awake()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
        }

        if (brain == null)
        {
            brain = GetComponentInParent<BeastBrain>();
        }

        if (actionSource == null)
        {
            actionSource = GetActionSource();
        }

        actionSource = ResolveActionSource(actionSource);
        CacheFlashRenderers();
    }

    void Update()
    {
        actionSource = ResolveActionSource(actionSource);

        if (animator == null || actionSource == null)
        {
            return;
        }

        stateTimer += Time.deltaTime;
        UpdateAttackVisualTimer();
        UpdateFeintVisualTimer();
        UpdateHitVisualTimer();
        UpdateHitReactionCooldown();
        UpdateHitFlash();

        string currentBrainAction = GetCurrentAction();

        if (isKnockedDown)
        {
            currentBrainAction = "Knockdown";
        }
        else if (hitVisualTimer > 0f)
        {
            currentBrainAction = "Hit";
        }
        else if (attackVisualTimer > 0f)
        {
            currentBrainAction = "Attack";
        }
        else if (feintVisualTimer > 0f)
        {
            currentBrainAction = "Feint";
        }

        string targetState = GetStateName(currentBrainAction);
        animator.speed = GetAnimationSpeed(currentBrainAction, targetState);

        if (targetState == lastRequestedState)
        {
            return;
        }

        if (stateTimer < minStateDuration)
        {
            return;
        }

        if (PlayState(targetState))
        {
            lastRequestedState = targetState;
            stateTimer = 0f;
        }
    }

    public void TriggerHitReaction()
    {
        if (isKnockedDown)
        {
            return;
        }

        StartHitFlash();

        if (hitReactionCooldown > 0f)
        {
            return;
        }

        hitVisualTimer = Mathf.Max(0.15f, hitVisualHoldTime);
        hitReactionCooldown = Mathf.Max(0f, minHitReactionInterval);
        attackVisualTimer = 0f;
        feintVisualTimer = 0f;
        lastRequestedState = "";
        stateTimer = minStateDuration;

        if (showAnimationEventDebug)
        {
            Debug.Log(gameObject.name + " TriggerHitReaction -> " + hitState);
        }

        PlayState(hitState);
    }

    public void TriggerKnockdownReaction()
    {
        isKnockedDown = true;
        StartHitFlash();
        hitVisualTimer = 0f;
        hitReactionCooldown = 0f;
        attackVisualTimer = 0f;
        feintVisualTimer = 0f;
        lastRequestedState = "";
        stateTimer = minStateDuration;
    }

    public void ResetCombatVisuals()
    {
        isKnockedDown = false;
        hitVisualTimer = 0f;
        hitReactionCooldown = 0f;
        StopHitFlash();
        attackVisualTimer = 0f;
        feintVisualTimer = 0f;
        wasRecentlyAttacked = false;
        lastRequestedState = "";
        stateTimer = minStateDuration;
    }

    void UpdateAttackVisualTimer()
    {
        bool hasRecentlyAttacked = HasRecentlyAttacked();

        if (hasRecentlyAttacked && !wasRecentlyAttacked)
        {
            activeAttackState = ChooseAttackState();
            attackVisualTimer = attackVisualHoldTime;
        }
        else if (attackVisualTimer > 0f)
        {
            attackVisualTimer -= Time.deltaTime;
        }

        wasRecentlyAttacked = hasRecentlyAttacked;
    }

    void UpdateFeintVisualTimer()
    {
        if (GetCurrentAction() == "Feint")
        {
            feintVisualTimer = feintVisualHoldTime;
        }
        else if (feintVisualTimer > 0f)
        {
            feintVisualTimer -= Time.deltaTime;
        }
    }

    void UpdateHitVisualTimer()
    {
        if (hitVisualTimer > 0f)
        {
            hitVisualTimer -= Time.deltaTime;
        }
    }

    void UpdateHitReactionCooldown()
    {
        if (hitReactionCooldown > 0f)
        {
            hitReactionCooldown -= Time.deltaTime;
        }
    }

    void CacheFlashRenderers()
    {
        flashRenderers = GetComponentsInChildren<Renderer>();
        flashPropertyBlock = new MaterialPropertyBlock();
        originalRendererColors = new Color[flashRenderers.Length];
        originalRendererBaseColors = new Color[flashRenderers.Length];

        for (int i = 0; i < flashRenderers.Length; i++)
        {
            if (flashRenderers[i] == null || flashRenderers[i].sharedMaterial == null)
            {
                originalRendererColors[i] = Color.white;
                originalRendererBaseColors[i] = Color.white;
                continue;
            }

            Material material = flashRenderers[i].sharedMaterial;
            originalRendererColors[i] = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            originalRendererBaseColors[i] = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : originalRendererColors[i];
        }
    }

    void StartHitFlash()
    {
        if (!useHitFlash)
        {
            return;
        }

        if (flashRenderers == null || flashRenderers.Length == 0)
        {
            CacheFlashRenderers();
        }

        hitFlashTimer = Mathf.Max(0.01f, hitFlashDuration);
        ApplyHitFlash();
    }

    void UpdateHitFlash()
    {
        if (hitFlashTimer <= 0f)
        {
            return;
        }

        hitFlashTimer -= Time.deltaTime;

        if (hitFlashTimer <= 0f)
        {
            StopHitFlash();
            return;
        }

        ApplyHitFlash();
    }

    void ApplyHitFlash()
    {
        if (flashRenderers == null || flashPropertyBlock == null)
        {
            return;
        }

        for (int i = 0; i < flashRenderers.Length; i++)
        {
            if (flashRenderers[i] == null)
            {
                continue;
            }

            Color flashColor = Color.Lerp(originalRendererColors[i], hitFlashColor, Mathf.Clamp01(hitFlashStrength));
            Color flashBaseColor = Color.Lerp(originalRendererBaseColors[i], hitFlashColor, Mathf.Clamp01(hitFlashStrength));

            flashRenderers[i].GetPropertyBlock(flashPropertyBlock);
            flashPropertyBlock.SetColor("_Color", flashColor);
            flashPropertyBlock.SetColor("_BaseColor", flashBaseColor);
            flashRenderers[i].SetPropertyBlock(flashPropertyBlock);
        }
    }

    void StopHitFlash()
    {
        hitFlashTimer = 0f;

        if (flashRenderers == null || flashPropertyBlock == null)
        {
            return;
        }

        flashPropertyBlock.Clear();

        for (int i = 0; i < flashRenderers.Length; i++)
        {
            if (flashRenderers[i] != null)
            {
                flashRenderers[i].SetPropertyBlock(flashPropertyBlock);
            }
        }
    }

    public void AnimationHitFrame()
    {
        ForwardAnimationEvent("AnimationHitFrame");
    }

    public void AnimationLightHitFrame()
    {
        ForwardAnimationEvent("AnimationLightHitFrame");
    }

    public void AnimationStrongHitFrame()
    {
        ForwardAnimationEvent("AnimationStrongHitFrame");
    }

    void ForwardAnimationEvent(string methodName)
    {
        if (showAnimationEventDebug)
        {
            Debug.Log(gameObject.name + " received animation event: " + methodName);
        }

        BeastBrain targetBrain = brain;

        if (targetBrain == null)
        {
            targetBrain = GetComponentInParent<BeastBrain>();
        }

        if (targetBrain != null)
        {
            MethodInfo brainMethod = targetBrain.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
            );

            if (brainMethod != null)
            {
                brainMethod.Invoke(targetBrain, null);
            }
            else if (showAnimationEventDebug)
            {
                Debug.LogWarning(gameObject.name + " could not find BeastBrain method: " + methodName);
            }

            return;
        }

        MethodInfo method = actionSource == null ? null : actionSource.GetType().GetMethod(
            methodName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (method != null)
        {
            method.Invoke(actionSource, null);
        }
        else if (showAnimationEventDebug)
        {
            Debug.LogWarning(gameObject.name + " animation event has no receiver: " + methodName);
        }
    }

    void LateUpdate()
    {
        Transform facingTarget = GetFacingTarget();

        if (!lockVisualFacingToTarget || facingTarget == null)
        {
            return;
        }

        Vector3 direction = facingTarget.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion lookRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        Quaternion offsetRotation = Quaternion.Euler(0f, modelYawOffset, 0f);
        transform.rotation = lookRotation * offsetRotation;
    }

    MonoBehaviour GetActionSource()
    {
        if (brain != null)
        {
            return brain;
        }

        BeastBrain parentBrain = GetComponentInParent<BeastBrain>();

        if (parentBrain != null)
        {
            return parentBrain;
        }

        MonoBehaviour[] components = GetComponentsInParent<MonoBehaviour>();

        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] != null && components[i].GetType().Name == "EnemyBeastBrain")
            {
                return components[i];
            }
        }

        return null;
    }

    MonoBehaviour ResolveActionSource(MonoBehaviour source)
    {
        if (brain != null)
        {
            return brain;
        }

        if (HasActionMembers(source))
        {
            return source;
        }

        if (source != null)
        {
            MonoBehaviour[] components = source.GetComponents<MonoBehaviour>();

            for (int i = 0; i < components.Length; i++)
            {
                if (HasActionMembers(components[i]))
                {
                    return components[i];
                }
            }
        }

        return GetActionSource();
    }

    bool HasActionMembers(MonoBehaviour source)
    {
        if (source == null)
        {
            return false;
        }

        return GetMemberValue(source, "CurrentAction") != null ||
               GetMemberValue(source, "currentAction") != null ||
               source.GetType().Name == "EnemyBeastBrain";
    }

    string GetCurrentAction()
    {
        if (brain != null)
        {
            return brain.CurrentAction;
        }

        object value = GetMemberValue(actionSource, "CurrentAction") ?? GetMemberValue(actionSource, "currentAction");

        if (value is string action && !string.IsNullOrEmpty(action))
        {
            return action;
        }

        return "Idle";
    }

    bool HasRecentlyAttacked()
    {
        if (brain != null)
        {
            return brain.HasRecentlyAttacked;
        }

        object propertyValue = GetMemberValue(actionSource, "HasRecentlyAttacked");

        if (propertyValue is bool boolValue)
        {
            return boolValue;
        }

        object timerValue = GetMemberValue(actionSource, "recentlyAttackedTimer");

        if (timerValue is float floatValue)
        {
            return floatValue > 0f;
        }

        return GetCurrentAction() == "Attack";
    }

    Transform GetFacingTarget()
    {
        if (brain != null)
        {
            return brain.target;
        }

        return GetMemberValue(actionSource, "target") as Transform;
    }

    object GetMemberValue(object source, string memberName)
    {
        if (source == null)
        {
            return null;
        }

        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        System.Type type = source.GetType();

        PropertyInfo property = type.GetProperty(memberName, flags);

        if (property != null)
        {
            return property.GetValue(source, null);
        }

        FieldInfo field = type.GetField(memberName, flags);

        if (field != null)
        {
            return field.GetValue(source);
        }

        return null;
    }

    string GetStateName(string action)
    {
        if (action == "Approach")
        {
            return moveState;
        }

        if (action == "Attack")
        {
            if (!string.IsNullOrEmpty(activeAttackState))
            {
                return activeAttackState;
            }

            return attackState;
        }

        if (action == "Hit")
        {
            return hitState;
        }

        if (action == "Knockdown")
        {
            return knockdownState;
        }

        if (action == "Retreat")
        {
            return retreatState;
        }

        if (action == "Strafe")
        {
            return strafeState;
        }

        if (action == "Feint")
        {
            return feintState;
        }

        return idleState;
    }

    float GetAnimationSpeed(string action, string targetState)
    {
        if (action == "Approach" || action == "Retreat" || action == "Strafe" || action == "Feint")
        {
            return moveAnimationSpeed;
        }

        if (action == "Attack")
        {
            return attackAnimationSpeed;
        }

        if (targetState == fallbackState)
        {
            return fallbackAnimationSpeed;
        }

        return idleAnimationSpeed;
    }

    bool PlayState(string stateName)
    {
        string playableStateName = GetPlayableStateName(stateName);

        if (!string.IsNullOrEmpty(playableStateName))
        {
            animator.CrossFade(playableStateName, crossFadeTime);
            if (showAnimationEventDebug)
            {
                Debug.Log(gameObject.name + " PlayState: " + playableStateName);
            }
            return true;
        }

        string replacementStateName = GetReplacementStateName(stateName);
        string playableReplacementName = GetPlayableStateName(replacementStateName);

        if (!string.IsNullOrEmpty(playableReplacementName))
        {
            animator.CrossFade(playableReplacementName, crossFadeTime);
            if (showAnimationEventDebug)
            {
                Debug.Log(gameObject.name + " PlayState replacement: " + playableReplacementName);
            }
            return true;
        }

        string playableFallbackName = useFallbackState ? GetPlayableStateName(fallbackState) : "";

        if (!string.IsNullOrEmpty(playableFallbackName))
        {
            animator.CrossFade(playableFallbackName, crossFadeTime);
            if (showAnimationEventDebug)
            {
                Debug.Log(gameObject.name + " PlayState fallback: " + playableFallbackName);
            }
            return true;
        }

        if (showAnimationEventDebug)
        {
            Debug.LogWarning(gameObject.name + " PlayState failed: " + stateName);
        }

        return false;
    }

    string ChooseAttackState()
    {
        if (randomAttackStates != null && randomAttackStates.Length > 0)
        {
            int startIndex = Random.Range(0, randomAttackStates.Length);

            for (int offset = 0; offset < randomAttackStates.Length; offset++)
            {
                string candidate = randomAttackStates[(startIndex + offset) % randomAttackStates.Length];

                if (!string.IsNullOrEmpty(GetPlayableStateName(candidate)))
                {
                    return candidate;
                }
            }
        }

        return attackState;
    }

    string GetReplacementStateName(string stateName)
    {
        if (stateName == attackState)
        {
            return fallbackState;
        }

        if (stateName == feintState)
        {
            return attackState;
        }

        if (stateName == hitState)
        {
            return idleState;
        }

        if (stateName == retreatState || stateName == strafeState)
        {
            return moveState;
        }

        return "";
    }

    string GetPlayableStateName(string stateName)
    {
        if (string.IsNullOrWhiteSpace(stateName))
        {
            return "";
        }

        int shortNameHash = Animator.StringToHash(stateName);
        string fullPathName = baseLayerName + "." + stateName;
        int fullPathHash = Animator.StringToHash(fullPathName);

        if (animator.HasState(0, shortNameHash))
        {
            return stateName;
        }

        if (animator.HasState(0, fullPathHash))
        {
            return fullPathName;
        }

        return "";
    }
}
