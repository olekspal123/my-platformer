using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 7f;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private LayerMask targetLayers;

    public Action<Projectile> OnFinished; // повернення в пул

    private int damage;
    private float dieAt;
    private bool released;

    public void Launch(Vector2 direction, int dmg)
    {
        released = false;
        damage   = dmg;
        dieAt    = Time.time + lifetime;
        transform.right = direction;
        GetComponent<Rigidbody2D>().linearVelocity = direction.normalized * speed;
    }

    private void Update()
    {
        if (!released && Time.time >= dieAt)
            Finish();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (released) return;

        // Реагуємо ТІЛЬКИ на шари з маски
        if ((targetLayers.value & (1 << other.gameObject.layer)) == 0) return;

        if (other.TryGetComponent(out IDamageable target))
            target.TakeDamage(damage, transform.position);

        Finish();
    }

    private void Finish()
    {
        released = true;
        OnFinished?.Invoke(this);
    }
}
