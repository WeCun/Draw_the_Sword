using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>显示章节区段、最近敌人、战斗预警和通关结算。</summary>
public class UI_Forest : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI areaName;
    [SerializeField] private TextMeshProUGUI objective;
    [SerializeField] private TextMeshProUGUI hint;
    [SerializeField] private TextMeshProUGUI message;
    [SerializeField] private RectTransform messageBackdrop;
    [SerializeField] private TextMeshProUGUI enemyName;
    [SerializeField] private Image health;
    [SerializeField] private GameObject targetPanel;
    [SerializeField] private GameObject victory;
    [SerializeField] private TextMeshProUGUI nextHunt;
    [SerializeField] private TextMeshProUGUI victoryTitle;
    [SerializeField] private TextMeshProUGUI victoryChapter;
    [SerializeField] private TextMeshProUGUI victoryStory;
    [SerializeField] private TextMeshProUGUI onward;
    private int _count;
    private Enemy _target;
    private string _intent;
    private string _direction;

    /// <summary>切换到指定区段的教学和目标。</summary>
    public void BeginArea(ForestChapter.Encounter area, bool night)
    {
        // 读档补选或刚点灯时暂停了时间，不能等上一条通知自行消失。
        CancelInvoke(nameof(ClearMessage));
        ClearMessage();
        objective.text = "";
        targetPanel.SetActive(false);
        areaName.text = area.title;
        hint.text = night ? "NIGHT HUNT    /    Leave the red column or dash through the lightning.    /    Q   Thunder" : area.hint;
        _count = -1;
    }

    /// <summary>按最近守卫或出口灯相对玩家的位移指引上下层，显示存活数量与守卫招式。</summary>
    public void Track(Enemy target, int count, Vector2 offset)
    {
        string direction = offset.x < 0 ? "<" : ">";
        if (Mathf.Abs(offset.y) > 4 && Mathf.Abs(offset.y) > Mathf.Abs(offset.x) * 0.65f)
            direction = offset.y > 0 ? "UP" : "DOWN";
        if (_count != count || _direction != direction)
        {
            _count = count;
            _direction = direction;
            string goal = count == 0 ? "Reach the lantern" : "Guards left   " + count;
            objective.text = direction == "<" ? "<   " + goal : goal + "   " + direction;
        }

        bool visible = target != null && Mathf.Abs(offset.x) < 14 && Mathf.Abs(offset.y) < 9;
        if (targetPanel.activeSelf != visible) targetPanel.SetActive(visible);
        if (!visible) return;
        float ratio = target.stats.currentHealth / (float)target.stats.GetMaxHealth();
        health.rectTransform.localScale = new Vector3(ratio, 1, 1);
        if (_target == target && _intent == target.Intent) return;
        _target = target;
        _intent = target.Intent;
        enemyName.text = string.IsNullOrEmpty(_intent) ? target.name : target.name + "    /    " + _intent;
    }

    /// <summary>短暂显示拾取和存档提示，后到的提示替换前一条。</summary>
    public void Notify(string text)
    {
        message.text = text;
        messageBackdrop.sizeDelta = new Vector2(message.preferredWidth * 1.2f + 80, messageBackdrop.sizeDelta.y);
        messageBackdrop.gameObject.SetActive(true);
        CancelInvoke(nameof(ClearMessage));
        Invoke(nameof(ClearMessage), 2.4f);
    }

    private void ClearMessage()
    {
        message.text = "";
        messageBackdrop.gameObject.SetActive(false);
    }

    /// <summary>显示完成界面，冻结世界直到返回标题。</summary>
    public void ShowVictory(bool night, bool emberfall)
    {
        if (emberfall)
        {
            victoryChapter.text = "C H A P T E R   I I     /     E M B E R F A L L";
            victoryTitle.text = night ? "Daybreak returns" : "The last ember";
            victoryStory.text = "Sunwing bows. The sky lanterns guide the lost home.";
            onward.gameObject.SetActive(false);
        }
        else
            victoryTitle.text = night ? "The night recedes" : "The forest awakens";
        nextHunt.text = night ? "[ N ]    Start a daylight run" : "[ N ]    Enter the Night Hunt";
        gameObject.SetActive(false);
        victory.SetActive(true);
        Time.timeScale = 0;
    }
}
