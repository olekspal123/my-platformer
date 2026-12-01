using UnityEngine;

public class Lever : MonoBehaviour, IInteractable
{
    [SerializeField] private GameObject target; // платформа, двері, міст
    [SerializeField] private SpriteRenderer spriteRenderer;

    private bool isOn;

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Interact()
    {
        isOn = !isOn;
        if (target != null)
            target.SetActive(isOn);

        if (spriteRenderer != null)
            spriteRenderer.flipX = isOn;
    }
}
