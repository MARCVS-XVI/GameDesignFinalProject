using TMPro;
using UnityEngine;

public class PlayerStatsUI : MonoBehaviour
{
    [Header("Player References")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GearLoadout gearLoadout;

    [Header("Gameplay HUD")]
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text attackText;
    [SerializeField] private TMP_Text defenseText;

    [Header("Gear Pull Panel")]
    [SerializeField] private GameObject gearPullPanel;

    [SerializeField] private TMP_Text armorRarityText;
    [SerializeField] private TMP_Text swordRarityText;
    [SerializeField] private TMP_Text shieldRarityText;

    private void Awake()
    {
        FindPlayerReferences();
    }

    private void Start()
    {
        FindPlayerReferences();
        RefreshAll();
    }

    private void Update()
    {
        RefreshHud();

        if (gearPullPanel != null &&
            gearPullPanel.activeInHierarchy)
        {
            RefreshEquippedRarities();
        }
    }

    private void FindPlayerReferences()
    {
        if (playerHealth == null && gearLoadout != null)
        {
            playerHealth =
                gearLoadout.GetComponentInParent<PlayerHealth>();

            if (playerHealth == null)
                playerHealth =
                    gearLoadout.GetComponentInChildren<PlayerHealth>(true);
        }

        if (gearLoadout == null && playerHealth != null)
        {
            gearLoadout =
                playerHealth.GetComponentInParent<GearLoadout>();

            if (gearLoadout == null)
                gearLoadout =
                    playerHealth.GetComponentInChildren<GearLoadout>(true);
        }

        if (playerHealth != null && gearLoadout != null)
            return;

        GameObject player = GameObject.FindWithTag("Player");

        if (player == null)
            return;

        if (playerHealth == null)
            playerHealth =
                player.GetComponentInChildren<PlayerHealth>(true);

        if (gearLoadout == null)
            gearLoadout =
                player.GetComponentInChildren<GearLoadout>(true);
    }

    public void RefreshAll()
    {
        RefreshHud();
        RefreshEquippedRarities();
    }

    private void RefreshHud()
    {
        if (hpText != null)
        {
            hpText.text = playerHealth != null
                ? $"HP- {playerHealth.CurrentHealth:0.#} / {playerHealth.maxHealth:0.#}"
                : "HP- -- / --";
        }

        if (attackText != null)
        {
            attackText.text = gearLoadout != null
                ? $"ATK- {gearLoadout.Attack}"
                : "ATK- --";
        }

        if (defenseText != null)
        {
            defenseText.text = gearLoadout != null
                ? $"DEF- {gearLoadout.Defense}"
                : "DEF- --";
        }
    }

    private void RefreshEquippedRarities()
    {
        if (gearLoadout == null)
        {
            WriteRarity(swordRarityText, "Sword", null);
            WriteRarity(shieldRarityText, "Shield", null);
            WriteRarity(armorRarityText, "Armor", null);
            return;
        }

        WriteRarity(
            swordRarityText,
            "Sword",
            gearLoadout.GetEquippedReward(GearSlot.Sword)
        );

        WriteRarity(
            shieldRarityText,
            "Shield",
            gearLoadout.GetEquippedReward(GearSlot.Shield)
        );

        WriteRarity(
            armorRarityText,
            "Armor",
            gearLoadout.GetEquippedReward(GearSlot.Armor)
        );
    }

    private static void WriteRarity(
        TMP_Text label,
        string slotName,
        GearReward reward)
    {
        if (label == null)
            return;

        if (reward == null)
        {
            label.text = slotName + ": None";
            label.color = new Color32(165, 165, 165, 255);
            return;
        }

        label.text = slotName + ": " + reward.rarity;

        switch (reward.rarity)
        {
            case RewardRarity.Common:
                label.color = new Color32(180, 180, 180, 255);
                break;

            case RewardRarity.Rare:
                label.color = new Color32(60, 175, 240, 255);
                break;

            case RewardRarity.Legendary:
                label.color = new Color32(245, 190, 65, 255);
                break;

            case RewardRarity.Mythic:
                label.color = new Color32(190, 95, 235, 255);
                break;
        }
    }
}