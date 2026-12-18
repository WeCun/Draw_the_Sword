using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>显示剑意槽和修习等级。选择界面在暂停时仍允许数字键和鼠标操作。</summary>
public class UI_SwordArts : MonoBehaviour
{
    [SerializeField] private Image[] pips;
    [SerializeField] private TextMeshProUGUI skillName;
    [SerializeField] private TextMeshProUGUI ranks;
    [SerializeField] private GameObject selection;
    [SerializeField] private TextMeshProUGUI lesson;
    [SerializeField] private TextMeshProUGUI[] choices;
    private int _displayedFocus = -1;
    private static readonly Color Gold = new Color32(255, 215, 114, 255);
    private static readonly Color Jade = new Color32(116, 244, 216, 255);

    private void Update()
    {
        SwordArts arts = PlayerManager.instance.player.Arts;
        if (arts.Focus != _displayedFocus) RefreshFocus(arts);
        if (!selection.activeSelf) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) Choose(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) Choose(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) Choose(2);
    }

    private void RefreshFocus(SwordArts arts)
    {
        _displayedFocus = arts.Focus;
        bool ready = arts.Focus == arts.Cost;
        skillName.text = ready ? "[Q]   THUNDER    READY" : "[Q]   THUNDER    " + arts.Focus + " / " + arts.Cost;
        skillName.color = ready ? Gold : Color.white;
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i].color = ready ? Gold : i < arts.Focus ? Jade : new Color32(75, 86, 113, 255);
        }
    }

    /// <summary>进入关卡或修习后刷新等级，旧存档可连续补选多盏灯。</summary>
    public void Refresh(SwordArts arts, bool choosing)
    {
        // 修习潮汐会减少所需的格数，新格宽仍覆盖整段剑意条。
        float width = 365f / arts.Cost;
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i].gameObject.SetActive(i < arts.Cost);
            pips[i].rectTransform.sizeDelta = new Vector2(width - 6, 10);
            pips[i].rectTransform.anchoredPosition = new Vector2((i + 0.5f) * width - 182.5f, 0);
        }
        RefreshFocus(arts);
        ranks.text = $"<color=#FFAB75>EMBER {arts.Rank(0)}</color>    <color=#87F1DD>GALE {arts.Rank(1)}</color>    <color=#A4BFFF>TIDE {arts.Rank(2)}</color>";
        selection.SetActive(choosing);
        if (!choosing) return;
        lesson.text = PlayerManager.instance.chapter.Emberfall
            ? $"E M B E R F A L L     /     {arts.Lessons + 1}   of   3"
            : $"L A N T E R N     /     0{arts.Lessons + 1}";
        for (int i = 0; i < choices.Length; i++)
            choices[i].text = $"[ {i + 1} ]     RANK   {arts.Rank(i) + 1}";
    }

    /// <summary>卡片按钮和数字键均由章节检查本次修习是否有效。</summary>
    public void Choose(int index)
    {
        PlayerManager.instance.chapter.Learn(index);
    }
}
