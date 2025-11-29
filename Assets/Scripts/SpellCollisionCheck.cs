using UnityEngine;

public class SpellCollisionCheck : MonoBehaviour
{
    [SerializeField] private SpellManager spellManager;

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;
        spellManager.SetMuzzleBlocked(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.isTrigger) return;
        spellManager.SetMuzzleBlocked(false);
    }
}
