using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>在各系统初始化背包与生命值前恢复进度，供存档灯和退出流程写入。</summary>
[DefaultExecutionOrder(-100)]
public class SaveManager : MonoBehaviour
{
    public static SaveManager instance;
    // 标题直达使用独立存档，死亡重载和下一轮夜猎都沿用所选槽位。
    public static bool EmberTrial { get; set; }

    [SerializeField] private string fileName;
    [SerializeField] private bool encryptData;
    
    private GameData gameData;
    private List<ISaveManager> saveManagers;
    private FileDataHandler dataHandler;

    private void Awake()
    {
        if (instance != null)
            Destroy(instance.gameObject);
        else
            instance = this;
        
        saveManagers = FindAllSaveManagers();
        if (gameObject.scene.name == "StartScene") EmberTrial = false;
        string slot = EmberTrial ? "ember-" + fileName : fileName;
        dataHandler = new FileDataHandler(Application.persistentDataPath, slot, encryptData);
    }

    private void Start()
    {
        LoadGame();
    }

    private void NewGame()
    {
        gameData = new GameData { emberfall = EmberTrial };
    }

    private void LoadGame()
    {
        //game data = data from data handle
        gameData = dataHandler.Load();
        
        if (gameData == null)
        {
            NewGame();
        }

        foreach (ISaveManager saveManager in saveManagers)
        {
            saveManager.LoadData(gameData);
        }
    }

    /// <summary>将当前装备和已解锁的安全存档点一并写入。</summary>
    public void SaveGame()
    {
        //把这里的总gameData传递到各个需要保存数据的地方进行数据保存
        foreach (ISaveManager saveManager in saveManagers)
        {
            saveManager.SaveData(ref gameData);
        }
        
        if (saveManagers.Count > 0)
        {
            //data handle save gameData
            dataHandler.Save(gameData);
        }
    }
    
    //仅在整个应用程序退出时触发,当用户主动关闭游戏（如点击窗口关闭按钮、退出移动端App）时才会调用。
    //与场景切换无关,场景切换属于应用程序内部状态变化，不会触发应用级的退出事件。
    private void OnApplicationQuit()
    {
        if (gameData != null) SaveGame();
    }

    private List<ISaveManager> FindAllSaveManagers()    
    {
        // 保留旧接口的实例顺序，保证穿戴属性和重生位置按原先顺序恢复。
        return FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.InstanceID).OfType<ISaveManager>().ToList();
    }

    [ContextMenu("Delete data file")]
    public void DeleteSaveDate()
    {
        dataHandler = new FileDataHandler(Application.persistentDataPath, fileName, encryptData);
        dataHandler.Delete();
    }
    
    public bool HasSaveDate()
    {
        if (dataHandler.Load() == null)
        {
            return false;
        }

        return true;
    }
}
