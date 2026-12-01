using UnityEngine;

public class PlayerHealth : Health
{
    [SerializeField] private PlayerRespawn respawn;

    [Header("Канали подій")]
    [SerializeField] private IntEventSO healthChanged;
    [SerializeField] private IntEventSO maxHealthChanged;

    // Start, а НЕ Awake: усі OnEnable у сцені вже відпрацювали, тобто HUD уже підписався
    private void Start()
    {
        if (maxHealthChanged != null) maxHealthChanged.Raise(Max);
        if (healthChanged != null)    healthChanged.Raise(Current);
    }

    protected override void OnHealthChanged()
    {
        if (healthChanged != null)
            healthChanged.Raise(Current);
    }

    protected override void Die()
    {
        respawn.Respawn();
        ResetHealth(); // ResetHealth сам викличе OnHealthChanged
    }
}
