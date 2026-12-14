using TMPro;
using UnityEngine;

public class DamageNumberFont : MonoBehaviour
{
    [Header("Damage Number Font")]
    [SerializeField]
    private TMP_FontAsset damageNumberFont;

    private void Awake()
    {
        if (damageNumberFont != null)
        {
            FloatingDamageNumber.SetFont(
                damageNumberFont
            );
        }
    }
}