using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>显示实际冲刺剩余时间，避免菜单或不可行动时误触发图标。</summary>
public class UI_InGame : MonoBehaviour
{
    [SerializeField] private Image dashImage;

    private void Update()
    {
        Player player = PlayerManager.instance.player;
        dashImage.fillAmount = player.DashRemaining / player.dashCooldown;
    }
}
