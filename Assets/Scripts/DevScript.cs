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
            GameObject player =
                GameObject.FindWithTag("Player");

            if (player != null)
            {
                playerLoadout =
                    player.GetComponentInChildren<GearLoadout>(true);
            }
        }
    }

    private void Update()
    {

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        bool shiftPressed =
            keyboard.leftShiftKey.isPressed ||
            keyboard.rightShiftKey.isPressed;

        bool pPressed =
            keyboard.pKey.wasPressedThisFrame;

        if (shiftPressed && pPressed)
        {
            ApplyTestReward();
        }

    }

    private void ApplyTestReward()
    {
        playerLoadout.Apply(devItem);

        Debug.Log(
            "[DEBUG] Applied reward: " +
            devItem.rewardName
        );
    }
}