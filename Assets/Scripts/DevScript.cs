using UnityEngine;
using UnityEngine.InputSystem;

public class DevScript : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GearLoadout playerLoadout;

    [Header("DevItem")]
    [SerializeField] private GearReward devItem;

    private void Awake()
    {
        if (playerLoadout == null)
        {
            playerLoadout = GetComponent<GearLoadout>();
        }

        if (playerLoadout == null)
        {
            GameObject player = GameObject.FindWithTag("Player");

            if (player != null)
            {
                playerLoadout = player.GetComponentInChildren<GearLoadout>(true);
            }
        }
    }

    private void Update()
    {
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        bool shiftPressed = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        bool oPressed = keyboard.oKey.wasPressedThisFrame;

        if (shiftPressed && oPressed)
        {
            ApplyTestReward();
        }
        #endif
    }

    private void ApplyTestReward()
    {
        if (playerLoadout == null || devItem == null)
        {
            Debug.LogWarning("[DEBUG] DevScript is missing the loadout or dev item.");
            return;
        }

        playerLoadout.Apply(devItem);

        Debug.Log("[DEBUG] Applied reward: " + devItem.rewardName);
    }
}