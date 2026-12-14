using TMPro;
using UnityEngine;

public class FloatingDamageNumber : MonoBehaviour
{
    public enum PopupType
    {
        EnemyDamage,
        CriticalDamage,
        PlayerDamage,
        Blocked,
        Healing
    }

    private TextMeshPro label;
    private static TMP_FontAsset customFont;
    private Color originalColor;
    private Camera mainCamera;
    private float elapsed;
    private float lifetime = 0.95f;
    private float riseSpeed = 1.15f;
    private float sidewaysSpeed;

    public static void SetFont(TMP_FontAsset font)
    {
        customFont = font;
    }

    public static void ShowDamage(Vector3 position, float damage, bool critical = false)
    {
        if (damage > 0f)
            Spawn(position, FormatAmount(damage),
                critical ? PopupType.CriticalDamage : PopupType.EnemyDamage);
    }

    public static void ShowPlayerDamage(Vector3 position, float damage)
    {
        if (damage > 0f)
            Spawn(position, "-" + FormatAmount(damage), PopupType.PlayerDamage);
    }
    public static void ShowBlocked(Vector3 position)
    {
        Spawn(position, "BLOCK!", PopupType.Blocked);
    }

    public static void ShowHealing(Vector3 position, float amount)
    {
        if (amount > 0f)
            Spawn(position, "+" + FormatAmount(amount), PopupType.Healing);
    }

    private static string FormatAmount(float amount)
    {
        return amount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }
    private static void Spawn(Vector3 position, string message, PopupType type)
    {
        GameObject popup = new GameObject("Floating Combat Text");
        popup.transform.position = position +
            new Vector3(Random.Range(-0.18f, 0.18f), 0f, Random.Range(-0.1f, 0.1f));
        popup.transform.localScale = Vector3.one * 2.1f;


        TextMeshPro text = popup.AddComponent<TextMeshPro>();

        if (customFont != null)
        {
            text.font = customFont;
        }

        text.text = message;
        text.fontSize = type == PopupType.CriticalDamage ? 5f : 4f;
        text.alignment = TextAlignmentOptions.Center;
        Color color;
        switch (type)
        {
            case PopupType.CriticalDamage:
                color = new Color(1f, 0.85f, 0.15f); // Gold
                break;
            case PopupType.PlayerDamage:
                color = new Color(1f, 0.33f, 0.33f); // Red
                break;
            case PopupType.Blocked:
                color = new Color(0.3f, 0.88f, 1f); // Cyan
                break;
            case PopupType.Healing:
                color = new Color(0.35f, 1f, 0.48f); // Green
                break;
            default:
                color = Color.white;
                break;
        }

        if (type == PopupType.CriticalDamage)
            text.text = "CRIT " + message;

        text.color = color;

        MeshRenderer meshRenderer = popup.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
            meshRenderer.sortingOrder = 200;

        FloatingDamageNumber animation = popup.AddComponent<FloatingDamageNumber>();
        animation.Initialize(text, color, type);
    }
    private void Initialize(TextMeshPro text, Color color, PopupType type)
    {
        label = text;
        originalColor = color;
        mainCamera = Camera.main;
        sidewaysSpeed = Random.Range(-0.22f, 0.22f);
        if (type == PopupType.CriticalDamage)
        {
            lifetime = 1.2f;
            riseSpeed = 1.4f;
        }

        FaceCamera();
    }

    private void LateUpdate()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3.up * riseSpeed + Vector3.right * sidewaysSpeed)
            * Time.deltaTime;
        FaceCamera();

        float progress = elapsed / lifetime;
        Color faded = originalColor;
        faded.a = Mathf.Clamp01((1f - progress) * 2f);
        if (label != null)
            label.color = faded;
    }

    private void FaceCamera()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null && Camera.allCamerasCount > 0)
                mainCamera = Camera.allCameras[0];
        }
        if (mainCamera != null)
            transform.rotation = mainCamera.transform.rotation;
    }
}