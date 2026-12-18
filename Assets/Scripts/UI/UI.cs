using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>控制游戏内菜单、暂停和从存档灯重试的流程。</summary>
[DefaultExecutionOrder(-20)]
public class UI : MonoBehaviour
{
    public GameObject characterInformation;
    public GameObject settingUI;
    public GameObject[] inventory;
    
    public UI_ItemTip itemTip;
    public UI_EquipmentTip equipmentTip;
    [SerializeField] private ScreenFader screenFader;

    [SerializeField] private GameObject forestHud;
    [SerializeField] private GameObject deadBackGround;
    [SerializeField] private TextMeshProUGUI deadText;
    [SerializeField] private float charDelay;
    [SerializeField] private GameObject deadTip;
    
    private bool canRestart = false;
    private bool _paused;
    
    private void Start()
    {
        StartCoroutine(ScreenFateOut());
        //screenFader.FadeOut();
    }

    private void Update()
    {
        PlayerManager manager = PlayerManager.instance;
        if (manager.chapter.Complete || manager.chapter.Choosing) return;

        if (manager.player.stats.IsDead)
        {
            if (canRestart && Input.GetKeyDown(KeyCode.Space))
            {
                canRestart = false;
                SaveManager.instance.SaveGame();
                StartCoroutine(RestartGame());
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.B) && !settingUI.activeSelf)
            characterInformation.SetActive(!characterInformation.activeSelf);
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (characterInformation.activeSelf) characterInformation.SetActive(false);
            else settingUI.SetActive(!settingUI.activeSelf);
        }

        // 关闭按钮也会直接隐藏面板，统一从面板可见性恢复时间。
        bool paused = characterInformation.activeSelf || settingUI.activeSelf;
        if (_paused == paused) return;
        _paused = paused;
        forestHud.SetActive(!paused);
        Time.timeScale = paused ? 0 : 1;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1;
        Time.fixedDeltaTime = 0.02f;
    }

    public void SwitchInventory(GameObject targetInventory)
    {
        for (int i = 0; i < inventory.Length; i++)
        {
            if (inventory[i] == targetInventory)
            {
                inventory[i].SetActive(true);
            }
            else
            {
                inventory[i].SetActive(false);
            }
        }
        
        Inventory.instance.UpdateSlot();
    }

    public void GameOverOfDead()
    {
        deadBackGround.SetActive(true);
        string fullText = deadText.text;
        deadText.text = "";
        deadText.color = Color.red;
        StartCoroutine(ShowText(fullText, charDelay));
    }

    IEnumerator ShowText(string fullText, float delay)
    {
        for (int i = 0; i <= fullText.Length; i++)
        {
            deadText.text = fullText.Substring(0, i);
            yield return new WaitForSeconds(delay);
        }
        deadTip.SetActive(true);
        canRestart = true;
    }

    public IEnumerator RestartGame()
    {
        yield return screenFader.FadeIn();
        yield return StartCoroutine(SceneLoadManager.instance.LoadGameSceneAsync("MainScene"));
    }
    
    public IEnumerator ScreenFateOut()
    {
        yield return screenFader.FadeOut();
    }
    
    // public void LoadData(GameData _data)
    // {
    //     foreach (UI_VolumeSlider item in volumeSetting)
    //     {
    //         //通过PlayerPrefs来获取设置数据并且进行设置
    //         item.LoadVolume(PlayerPrefs.GetFloat(item.parameter, 1.0f));
    //     }
    //     
    //     // foreach (KeyValuePair<string, float> pair in _data.volumeSetting)
    //     // {
    //     //     foreach (UI_VolumeSlider item in volumeSetting)
    //     //     {
    //     //         if (item.parameter == pair.Key)
    //     //         {
    //     //             item.LoadVolume(pair.Value);
    //     //         }
    //     //     }
    //     // }
    // }
    //
    // public void SaveData(ref GameData _data)
    // {
    //     foreach (UI_VolumeSlider item in volumeSetting)
    //     {
    //         PlayerPrefs.SetFloat(item.parameter, item.slider.value);
    //     }
    //     PlayerPrefs.Save();
    //     
    //     // _data.volumeSetting.Clear();
    //     //
    //     // foreach (UI_VolumeSlider item in volumeSetting)
    //     // {
    //     //     _data.volumeSetting.Add(item.parameter, item.slider.value);
    //     // }
    // }

    //退出游戏
    public void ExitGame()
    {
        Application.Quit();
    }
}
