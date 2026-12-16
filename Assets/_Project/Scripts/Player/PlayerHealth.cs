using System;
using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1)] private int maximum = 100;

    [Header("Health Debug")]
    [SerializeField] private int current;

    public int Maximum => Mathf.Max(1, maximum);
    public int Current => current;

    public event Action Changed;

    void Awake()
    {
        ResetHealth();
    }

    public void ResetHealth()
    {
        Set(Maximum);
    }

    public void TakeDamage(int amount)
    {
        if (Time.timeScale == 0f ||
            Current == 0 ||
            amount <= 0)
        {
            return;
        }

        Set(Current - Mathf.Min(amount, Current));
    }

    public void Heal(int amount)
    {
        if (Current == 0 || amount <= 0)
            return;

        Set(Current + Mathf.Min(amount, Maximum - Current));
    }

    void Set(int value)
    {
        current = Mathf.Clamp(value, 0, Maximum);
        Changed?.Invoke();
    }
}
