using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>持有主角和当前章节，存档只记录安全的重生位置。</summary>
public class PlayerManager : MonoBehaviour, ISaveManager
{
    public static PlayerManager instance;
    public Player player;
    public ForestChapter chapter;

    public int currency;
    private void Awake()
    {
        if (instance != null)
            Destroy(instance.gameObject);
        else
            instance = this;
    }

    /// <summary>旧版本没有存档灯记录，从林地入口开始，保留物品。</summary>
    public void LoadData(GameData _data)
    {
        currency = _data.currency;
        chapter.Restore(_data.forestStage);
    }

    /// <summary>保存已完成区段，不记录坠落或死亡中的瞬时坐标。</summary>
    public void SaveData(ref GameData _data)
    {
        _data.currency = currency;
        _data.forestStage = chapter.Stage;
    }
}
