using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color activatedTint = new Color(0.55f, 0.95f, 1f, 1f);

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Не перевіряємо тег — перевіряємо наявність компонента.
        // Так точка працює з будь-ким, у кого є респавн
        if (other.TryGetComponent<PlayerRespawn>(out var respawn))
        {
            respawn.SetCheckpoint(transform.position);
            SaveSystem.Save(GameProgress.ToData());
            if (spriteRenderer != null)
                spriteRenderer.color = activatedTint;
        }
    }
}
