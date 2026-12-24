using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AmbushTrigger : MonoBehaviour
{
    [SerializeField] GameObject[] enemies = new GameObject[0];
    [SerializeField, Min(0f)] float warningSeconds = 1.2f;
    [SerializeField] float markerHeight = 0.8f;
    readonly List<GameObject> markers = new List<GameObject>();
    bool triggered;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        triggered = true;
        StartCoroutine(EnterAfterWarning());
    }

    IEnumerator EnterAfterWarning()
    {
        Sprite icon = Resources.Load<Sprite>("Level2/EnemyWarning");
        if (warningSeconds > 0f && icon)
        {
            foreach (GameObject enemy in enemies)
            {
                if (!enemy || enemy.activeInHierarchy) continue;
                AddMarker(icon, enemy.transform.position + Vector3.up * markerHeight);
            }
            float elapsed = 0f;
            while (elapsed < warningSeconds)
            {
                float scale = 0.65f + 0.08f * Mathf.Sin(elapsed * 12f);
                foreach (GameObject marker in markers)
                    if (marker) marker.transform.localScale = Vector3.one * scale;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        ClearMarkers();
        foreach (GameObject enemy in enemies)
            if (enemy) enemy.SetActive(true);
    }

    void AddMarker(Sprite icon, Vector3 position)
    {
        var marker = new GameObject("Enemy warning");
        marker.transform.position = position;
        var renderer = marker.AddComponent<SpriteRenderer>();
        renderer.sprite = icon;
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 20;
        markers.Add(marker);
    }

    void ClearMarkers()
    {
        foreach (GameObject marker in markers)
            if (marker) Destroy(marker);
        markers.Clear();
    }

    void OnDisable() => ClearMarkers();
}
