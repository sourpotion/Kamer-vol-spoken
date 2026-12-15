using System;
using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1)] int maximum = 100;
    public int Maximum => Mathf.Max(1, maximum);
    public int Current { get; private set; }
    public event Action Changed;
    void Awake() => ResetHealth();
    public void ResetHealth() => Set(Maximum);
    public void TakeDamage(int amount)
    {
        if (Time.timeScale == 0f || Current == 0 || amount <= 0) return;
        Set(Current - Mathf.Min(amount, Current));
    }

    public void Heal(int amount)
    {
        if (Current == 0 || amount <= 0) return;
        Set(Current + Mathf.Min(amount, Maximum - Current));
    }
    void Set(int value) { Current = value; Changed?.Invoke(); }
}
