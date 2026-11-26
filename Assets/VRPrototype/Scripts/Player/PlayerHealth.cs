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
    public void TakeDamage(int amount) => Set(Current - Mathf.Clamp(amount, 0, Current));
    public void Heal(int amount) => Set(Current + Mathf.Clamp(amount, 0, Maximum - Current));
    void Set(int value) { Current = value; Changed?.Invoke(); }
}