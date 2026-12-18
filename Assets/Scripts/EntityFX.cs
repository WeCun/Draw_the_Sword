using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>控制角色受击闪烁和敌人出招前的颜色提示。</summary>
public class EntityFX : MonoBehaviour
{
    protected SpriteRenderer sr;
    protected Color initialColor;
    
    public virtual void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        initialColor = sr.color;
    }

    /// <summary>蓄力期间显示暖色警告，结束后恢复敌人原色。</summary>
    public void Warn(bool active)
    {
        sr.color = active ? new Color(1f, 0.38f, 0.2f) : initialColor;
    }

    public void RedColorBlink()
    {
        if (sr.color == Color.red)
            sr.color = initialColor;
        else
            sr.color = Color.red;
    }

    public void CancelColorChange()
    {
        //会立即停止当前脚本中所有通过Invoke或InvokeRepeating启动的方法
        CancelInvoke("RedColorBlink");
        CancelInvoke("InvincibleBlink");
        sr.color = initialColor;
    }

    public void InvincibleBlink()
    {
        if (sr.color != initialColor)
        {
            sr.color = initialColor;
        }
        else
        {
            sr.color = new Color(1, 1, 1, 0.3f);
        }
    }
}
