using System;
using UnityEngine;

/// <summary>本轮旅途的三种剑术修习。等级随营灯存档，剑意只在本次战斗和探索之间保留。</summary>
[Serializable]
public class SwordArts
{
    [SerializeField] private int ember;
    [SerializeField] private int gale;
    [SerializeField] private int tide;

    public int Lessons => ember + gale + tide;
    public int Focus { get; private set; }
    public int Cost => 5 - tide;
    public float ComboPower => 1f + 0.4f * ember;
    public float DrawBonus => 0.5f * gale;
    public float DashRecovery => 1f - 0.18f * gale;
    public int ThunderHealing => 3 * tide;

    /// <summary>按营灯卡片顺序读取等级，供战斗和选择界面共用。</summary>
    public int Rank(int index) => index switch
    {
        0 => ember,
        1 => gale,
        2 => tide,
        _ => throw new ArgumentOutOfRangeException(nameof(index))
    };

    /// <summary>每盏营灯选一次。降低消耗时保留已有剑意，最多保留一次施放量。</summary>
    public void Learn(int index)
    {
        switch (index)
        {
            case 0: ember++; break;
            case 1: gale++; break;
            case 2: tide++; break;
            default: throw new ArgumentOutOfRangeException(nameof(index));
        }
        Focus = Mathf.Min(Focus, Cost);
    }

    /// <summary>仅有效命中增加剑意，返回本次是否刚好蓄满。</summary>
    public bool GainFocus()
    {
        if (Focus == Cost) return false;
        Focus++;
        return Focus == Cost;
    }

    /// <summary>落雷起手时消耗全部剑意，防止同一段动画重复释放。</summary>
    public void SpendFocus()
    {
        Focus = 0;
    }
}
