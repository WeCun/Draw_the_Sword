using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>按守卫、路障和灯的位置推进两个章节，只在清场并抵达灯下时保存进度。</summary>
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
    [SerializeField] private Encounter[] emberAreas;
    [SerializeField] private Transform emberEntrance;
    [SerializeField] private UI_Forest hud;
    [SerializeField] private UI_SwordArts training;
    [SerializeField] private NightHunt nightHunt;
    [SerializeField] private Transform entrance;
    [SerializeField] private float fallLimit;
    [SerializeField] private GameObject trophy;
    public int Stage { get; private set; }
    public bool Emberfall { get; private set; }
    private Encounter[] Areas => Emberfall ? emberAreas : encounters;
    public bool Complete => Stage == Areas.Length;
    public bool Night { get; private set; }
    // 独立挑战补齐第一章三次修习。云桥上的灯只作存档，不继续叠加流派等级。
    public bool Choosing => !Complete && _player.Arts.Lessons < (Emberfall ? encounters.Length - 1 : Stage);
    private Player _player;

    /// <summary>恢复已点亮的灯，清除已通过的敌群，未完成区段重新挑战。</summary>
    public void Restore(int stage, bool night, bool emberfall)
    {
        _player = PlayerManager.instance.player;
        Emberfall = emberfall;
        Night = night;
        nightHunt.gameObject.SetActive(night);
        emberEntrance.gameObject.SetActive(Emberfall);
        if (Emberfall)
        {
            foreach (var area in encounters)
                foreach (var guard in area.guards)
                    guard.gameObject.SetActive(false);
        }

        // 已通关的存档从最后一盏营灯重战首领，保留已收集的装备。
        Stage = stage == Areas.Length ? stage - 1 : stage;
        Transform start = Emberfall ? emberEntrance : entrance;
        _player.transform.position = Stage == 0 ? start.position : Areas[Stage - 1].lantern.transform.position;
        for (int i = 0; i < Areas.Length; i++)
        {
            Encounter area = Areas[i];
            area.barrier.SetActive(i >= Stage);
            area.lantern.color = i < Stage ? Color.white : Color.gray;
            foreach (var guard in area.guards)
            {
                // 只在读入新场景时加一次，敌人的 Start 会使用新上限初始化血量。
                if (night)
                {
                    var stats = guard.GetComponent<EnemyStats>();
                    stats.maxHealth.AddModifier(stats.GetMaxHealth() / 2);
                }
                guard.gameObject.SetActive(i == Stage);
            }
        }
        hud.BeginArea(Areas[Stage], night);
        training.Refresh(_player.Arts, Choosing);
        if (Choosing) Time.timeScale = 0;
    }

    private void Update()
    {
        if (Complete)
        {
            if (Input.GetKeyDown(KeyCode.N)) StartNextHunt();
            else if (Input.GetKeyDown(KeyCode.E) && !Emberfall)
            {
                // 从森林进入云桥保留已学剑术与装备，重新从日落开始。
                Stage = 0;
                Emberfall = true;
                Night = false;
                SaveManager.instance.SaveGame();
                SceneManager.LoadScene("MainScene");
            }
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
        Encounter area = Areas[Stage];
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

        Vector2 lantern = area.lantern.transform.position;
        Vector2 objective = remaining > 0 ? (Vector2)nearest.transform.position : lantern;
        hud.Track(nearest, remaining, objective - position);
        if (Night) nightHunt.Tick(nearest, _player);
        if (remaining > 0) return;
        if (area.barrier.activeSelf)
        {
            area.barrier.SetActive(false);
            area.lantern.color = Color.white;
            if (!Emberfall && Stage == encounters.Length - 1) trophy.SetActive(true);
        }
        // 必须在灯旁站稳，不能从高枝掠过或在桥下误触存档与修习。
        if (Mathf.Abs(position.x - lantern.x) <= 1.35f && Mathf.Abs(position.y - lantern.y) < 0.75f
            && _player.GroundDetected())
            LightLantern();
    }

    private void LightLantern()
    {
        Stage++;
        _player.stats.currentHealth = _player.stats.GetMaxHealth();
        SaveManager.instance.SaveGame();
        if (Complete)
        {
            hud.ShowVictory(Night, Emberfall);
            return;
        }

        Encounter area = Areas[Stage];
        foreach (var guard in area.guards) guard.gameObject.SetActive(true);
        hud.BeginArea(area, Night);
        if (Choosing)
        {
            training.Refresh(_player.Arts, true);
            Time.timeScale = 0;
        }
        else
        {
            _player.Feedback.LightLantern();
            hud.Notify("LANTERN LIT    /    HP restored and progress saved");
        }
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
        hud.Notify(Emberfall ? "ARTS READY    /    Slash incoming feathers to send them back" :
            "LANTERN LIT    /    HP restored and training saved");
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
