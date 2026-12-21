using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class TutorialSign : MonoBehaviour
{
    [TextArea] public string message = "WASD: Move    Mouse: Aim    Left click: Shoot";
    bool visible;
    void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) visible = true;
    }
    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) visible = false;
    }
    void OnGUI()
    {
        if (visible && Time.timeScale > 0)
            GUI.Box(new Rect(Screen.width / 2 - 220, 48, 440, 54), message);
    }
}
