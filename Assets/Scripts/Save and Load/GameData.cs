using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>记录角色已解锁的林地存档点和物品栏，装备按部位保存。</summary>
[Serializable]
public class GameData
{
    public int currency;

    public SerializableDictionary<int, string> inventory;
    public SerializableDictionary<string, int> stash;
    public SerializableDictionary<string, int> stashPos;
    
    public int forestStage;
    public bool nightHunt;
    public bool emberfall;
    public SwordArts swordArts;
    public SerializableDictionary<int, string> equipped;

    //public SerializableDictionary<string, float> volumeSetting;
    
    public GameData()
    {
        currency = 0;
        inventory = new SerializableDictionary<int, string>();
        stash = new SerializableDictionary<string, int>();
        stashPos = new SerializableDictionary<string, int>();
        equipped = new SerializableDictionary<int, string>();
        
        //volumeSetting = new SerializableDictionary<string, float>();
    }
}
