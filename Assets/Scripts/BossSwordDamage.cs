using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class BossSwordDamage : MonoBehaviour
{
    [Min(0f)] public float swordDamage;
    private GameObject player;
    private void Awake() {
        player = GameObject.FindWithTag("Player");
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // deal damage to the player
            if(!player.GetComponent<PlayerController>().GetInvulnerable())
            {
            PlayerHealth playerHealth =
                other.GetComponentInParent<PlayerHealth>();

            playerHealth.TakeDamage(swordDamage);
            }
        }
    }
}
