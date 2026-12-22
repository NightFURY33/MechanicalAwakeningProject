using UnityEngine;

public class AmbushTrigger : MonoBehaviour
{
    [SerializeField] GameObject[] enemies;
    bool triggered;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;

        triggered = true;

        foreach (GameObject enemy in enemies)
        {
            if (enemy != null) enemy.SetActive(true);
        }
    }
}