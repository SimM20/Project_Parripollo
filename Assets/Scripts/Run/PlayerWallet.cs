// PlayerWallet.cs
using System;
using UnityEngine;

public class PlayerWallet : MonoBehaviour
{
    [SerializeField] private float startingMoney = 1000f;
    public float Money { get; private set; }
    public event Action<float> OnMoneyChanged;
    
    public static PlayerWallet Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        
        if (GameSession.IsTimeAttack)
            Money = 0f;
        else if (GameSession.StoryConfig != null)
            Money = GameSession.StoryConfig.startingMoney;
        else
            Money = startingMoney;
    }

    public bool CanAfford(float amount) => amount <= Money + 0.0001f;

    public bool TrySpend(float amount)
    {
        if (!CanAfford(amount)) return false;
        Money -= amount;
        OnMoneyChanged?.Invoke(Money);
        return true;
    }

    public void Add(float amount)
    {
        Money += amount;
        OnMoneyChanged?.Invoke(Money);
    }

    public void SetMoneyDirectly(float amount)
    {
        Money = Mathf.Max(0f, amount);
        OnMoneyChanged?.Invoke(Money);
    }
    
    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
