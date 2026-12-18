using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>按守卫、路障和灯的位置推进森林关卡，只在清场并抵达灯下时保存进度。</summary>
public class ForestChapter : MonoBehaviour
{
    /// <summary>每个区段的敌人、出口及教学提示在场景中配置。</summary>
    [Serializable]
    public class Encounter
    {
        public string title;
        public string hint;
        public Enemy[] guards;
        public GameObject barrier;
        public SpriteRenderer lantern;
    }

    [SerializeField] private Encounter[] encounters;
    [SerializeField] private UI_Forest hud;
    [SerializeField] private UI_SwordArts training;
    [SerializeField] private NightHunt nightHunt;
    [SerializeField] private Transform entrance;
    [SerializeField] private float fallLimit;
    [SerializeField] private GameObject trophy;
    public int Stage { get; private set; }
    public bool Complete => Stage == encounters.Length;
    public bool Night { get; private set; }
    public bool Choosing => !Complete && _player.Arts.Lessons < Stage;
    private Player _player;

    /// <summary>恢复已点亮的灯，清除已通过的敌群，未完成区段重新挑战。</summary>
    public void Restore(int stage, bool night)
    {
        _player = PlayerManager.instance.player;
        // 已通关的存档从最后一盏营灯重战首领，保留已收集的装备。
        if (stage == encounters.Length) stage--;
        Stage = stage;
        Night = night;
        nightHunt.gameObject.SetActive(night);
        _player.transform.position = stage == 0 ? entrance.position : encounters[stage - 1].lantern.transform.position;
        for (int i = 0; i < encounters.Length; i++)
        {
            Encounter area = encounters[i];
            area.barrier.SetActive(i >= stage);
            area.lantern.color = i < stage ? Color.white : Color.gray;
            foreach (var guard in area.guards)
            {
                // 只在读入新场景时加一次，敌人的 Start 会使用新上限初始化血量。
                if (night)
                {
                    var stats = guard.GetComponent<EnemyStats>();
                    stats.maxHealth.AddModifier(stats.GetMaxHealth() / 2);
                }
                guard.gameObject.SetActive(i == stage);
            }
        }
        hud.BeginArea(encounters[stage], night);
        training.Refresh(_player.Arts, Choosing);
        if (Choosing) Time.timeScale = 0;
    }

    private void Update()
    {
        if (Complete)
        {
            if (Input.GetKeyDown(KeyCode.N)) StartNextHunt();
            else if (Input.GetKeyDown(KeyCode.Return)) SceneManager.LoadScene("StartScene");
            return;
        }

        // 跌出地图只触发一次死亡，读档不保存悬空位置。
        if (_player.stats.IsDead || Time.timeScale == 0) return;
        if (_player.transform.position.y < fallLimit)
        {
            _player.stats.TakeDamage(_player.stats.currentHealth);
            return;
        }

        // 目标提示优先指向最近的存活敌人，允许回头找漏掉的守卫。
        Encounter area = encounters[Stage];
        Vector2 position = _player.transform.position;
        Enemy nearest = null;
        int remaining = 0;
        float distance = float.PositiveInfinity;
        foreach (var guard in area.guards)
        {
            if (guard == null || guard.stats.IsDead) continue;
            // 被击退到沟底的守卫也要结算，否则关卡会一直等待不可见的敌人。
            if (guard.transform.position.y < fallLimit)
            {
                guard.stats.TakeDamage(guard.stats.currentHealth);
                continue;
            }
            remaining++;
            float next = ((Vector2)guard.transform.position - position).sqrMagnitude;
            if (next >= distance) continue;
            nearest = guard;
            distance = next;
        }

        hud.Track(nearest, remaining, position.x);
        if (Night) nightHunt.Tick(nearest, _player);
        if (remaining > 0) return;
        if (area.barrier.activeSelf)
        {
            area.barrier.SetActive(false);
            area.lantern.color = Color.white;
            if (Stage == encounters.Length - 1) trophy.SetActive(true);
        }
        if (position.x >= area.lantern.transform.position.x - 0.6f)
            LightLantern();
    }

    private void LightLantern()
    {
        Stage++;
        _player.stats.currentHealth = _player.stats.GetMaxHealth();
        SaveManager.instance.SaveGame();
        if (Complete)
        {
            hud.ShowVictory(Night);
            return;
        }

        Encounter area = encounters[Stage];
        foreach (var guard in area.guards) guard.gameObject.SetActive(true);
        hud.BeginArea(area, Night);
        training.Refresh(_player.Arts, Choosing);
        Time.timeScale = 0;
    }

    /// <summary>选择当前灯的升级并立刻存档。重复读档不会再发放同一盏灯的奖励。</summary>
    public void Learn(int index)
    {
        if (!Choosing) return;
        _player.Arts.Learn(index);
        SaveManager.instance.SaveGame();
        training.Refresh(_player.Arts, Choosing);
        _player.Feedback.LightLantern();
        if (Choosing) return;

        Time.timeScale = 1;
        hud.Notify("LANTERN LIT    /    HP restored and training saved");
    }

    private void StartNextHunt()
    {
        // 昼夜轮换保留物品，重置本轮修习，避免重复叠加。
        Stage = 0;
        Night = !Night;
        _player.Arts = new SwordArts();
        SaveManager.instance.SaveGame();
        SceneManager.LoadScene("MainScene");
    }

    /// <summary>显示实际拾取的装备名和操作提示。</summary>
    public void ShowPickup(ItemData item)
    {
        hud.Notify(item.itemName + "    /    B  Inventory");
    }
}
