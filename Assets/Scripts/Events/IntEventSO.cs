using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Events/Int Event", fileName = "NewIntEvent")]
public class IntEventSO : ScriptableObject
{
    // private event, а не public Action: ззовні можна тільки підписатись і відписатись
    private event Action<int> listeners;

    public void Raise(int value) => listeners?.Invoke(value);

    public void Register(Action<int> callback)   => listeners += callback;
    public void Unregister(Action<int> callback) => listeners -= callback;

    // Ассет переживає зупинку гри в редакторі; скидаємо підписки при вивантаженні
    private void OnDisable() => listeners = null;
}
