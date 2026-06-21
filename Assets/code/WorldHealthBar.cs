using System.Reflection;
using UnityEngine;

public class WorldHealthBar : MonoBehaviour
{
    [Header("Target")]
    public MonoBehaviour healthSource;
    public Camera targetCamera;
    public Vector3 offset = new Vector3(0f, 2.2f, 0f);

    [Header("Bar")]
    public float width = 1.6f;
    public float height = 0.16f;
    public Color backgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);
    public Color fillColor = new Color(0.2f, 0.9f, 0.35f, 1f);
    public Color lowHealthColor = new Color(1f, 0.25f, 0.2f, 1f);
    public float lowHealthThreshold = 0.3f;

    private Transform barRoot;
    private Transform fillBar;

    void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        healthSource = ResolveHealthSource(healthSource);

        CreateBar();
    }

    void LateUpdate()
    {
        if (barRoot == null || fillBar == null)
        {
            return;
        }

        barRoot.position = transform.position + offset;

        if (targetCamera != null)
        {
            Vector3 direction = barRoot.position - targetCamera.transform.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                barRoot.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
        }

        float healthPercent = Mathf.Clamp01(GetHealthPercent());
        fillBar.localScale = new Vector3(width * healthPercent, height, 1f);
        fillBar.localPosition = new Vector3((-width * 0.5f) + (width * healthPercent * 0.5f), 0f, -0.01f);

        SpriteRenderer fillRenderer = fillBar.GetComponent<SpriteRenderer>();

        if (fillRenderer != null)
        {
            fillRenderer.color = healthPercent <= lowHealthThreshold ? lowHealthColor : fillColor;
        }
    }

    void CreateBar()
    {
        GameObject rootObject = new GameObject("WorldHealthBar");
        barRoot = rootObject.transform;

        GameObject backgroundObject = new GameObject("Background");
        backgroundObject.transform.SetParent(barRoot, false);
        backgroundObject.transform.localScale = new Vector3(width, height, 1f);
        SpriteRenderer backgroundRenderer = backgroundObject.AddComponent<SpriteRenderer>();
        backgroundRenderer.sprite = CreateWhiteSprite();
        backgroundRenderer.color = backgroundColor;
        backgroundRenderer.sortingOrder = 50;

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(barRoot, false);
        fillObject.transform.localScale = new Vector3(width, height, 1f);
        fillBar = fillObject.transform;

        SpriteRenderer fillRenderer = fillObject.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = CreateWhiteSprite();
        fillRenderer.color = fillColor;
        fillRenderer.sortingOrder = 51;
    }

    void OnDestroy()
    {
        if (barRoot != null)
        {
            Destroy(barRoot.gameObject);
        }
    }

    Sprite CreateWhiteSprite()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    float GetHealthPercent()
    {
        healthSource = ResolveHealthSource(healthSource);

        if (healthSource == null)
        {
            return 1f;
        }

        float current = GetFloatMember(healthSource, "currentHealth", GetFloatMember(healthSource, "CurrentHealth", 100f));
        float max = GetFloatMember(healthSource, "maxHealth", GetFloatMember(healthSource, "MaxHealth", 100f));

        if (max <= 0f)
        {
            return 0f;
        }

        return Mathf.Clamp01(current / max);
    }

    MonoBehaviour ResolveHealthSource(MonoBehaviour source)
    {
        if (IsHealthComponent(source))
        {
            return source;
        }

        MonoBehaviour[] components = GetComponents<MonoBehaviour>();

        for (int i = 0; i < components.Length; i++)
        {
            if (IsHealthComponent(components[i]))
            {
                return components[i];
            }
        }

        if (source != null)
        {
            MonoBehaviour[] sourceComponents = source.GetComponents<MonoBehaviour>();

            for (int i = 0; i < sourceComponents.Length; i++)
            {
                if (IsHealthComponent(sourceComponents[i]))
                {
                    return sourceComponents[i];
                }
            }
        }

        return source;
    }

    bool IsHealthComponent(MonoBehaviour component)
    {
        if (component == null)
        {
            return false;
        }

        System.Type type = component.GetType();

        return type.Name == "BeastHealth" ||
               HasMember(type, "currentHealth") ||
               HasMember(type, "CurrentHealth");
    }

    bool HasMember(System.Type type, string memberName)
    {
        BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        return type.GetField(memberName, flags) != null || type.GetProperty(memberName, flags) != null;
    }

    float GetFloatMember(object source, string memberName, float fallback)
    {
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
}
