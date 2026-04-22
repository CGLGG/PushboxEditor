using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class StepData
{
    public Vector2 playerPos;
    public List<Vector2> boxPositions;
}

public class LevelManager : MonoBehaviour
{
    private int currentLevelWidth = 0;
    private int currentLevelHeight = 0;
    [Header("配置引用")]
    public LevelSettings levelSettings;

    [Header("启动设置")]
    public bool autoLoadFirstLevelOnStart = true;
    public bool clearEditModeObjectsOnStart = true;

    [Header("关卡配置")]
    public TextAsset[] levelFiles;

    [Header("预制体配置")]
    public GameObject wallPrefab;
    public GameObject playerPrefab;
    public GameObject boxPrefab;
    public GameObject targetPrefab;

    public UIManager uiManager;

    private GameObject player;
    private LevelData currentLevelData;
    private int currentLevelIndex = 0;
    private List<StepData> stepHistory = new List<StepData>();
    private bool isGenerating = false;


    private int maxUnlockedLevel = 1;
    private const string SaveKey_MaxUnlockedLevel = "PushBox_MaxUnlockedLevel";

    private void Start()
    {
        Debug.Log("【LevelManager】Start() 执行了！");

      
        LoadSaveData();

        
        // if (clearEditModeObjectsOnStart)
        // {
        //     ClearLevel(true);
        // }

        // if (autoLoadFirstLevelOnStart && levelFiles != null && levelFiles.Length > 0)
        // {
        //     Debug.Log("【LevelManager】自动加载第一关...");
        //     LoadLevelByIndex(0);
        // }

        Debug.Log("【LevelManager】启动完成！等待玩家点击开始...");
    }

    // ---------------------- 撤销功能 ----------------------
    public void RecordStep()
    {
        if (player == null) return;
        StepData newStep = new StepData();
        newStep.playerPos = player.transform.position;
        newStep.boxPositions = new List<Vector2>();

        GameObject[] boxes = GameObject.FindGameObjectsWithTag("Box");
        foreach (var box in boxes)
        {
            newStep.boxPositions.Add(box.transform.position);
        }

        stepHistory.Add(newStep);
    }

    public void UndoStep()
    {
        if (stepHistory.Count <= 1) return;
        if (player == null) return;
        if (player.GetComponent<PlayerController>().isMoving) return;
        if (!player.GetComponent<PlayerController>().canMove) return;

        stepHistory.RemoveAt(stepHistory.Count - 1);
        StepData lastStep = stepHistory[stepHistory.Count - 1];

        player.transform.position = lastStep.playerPos;

        GameObject[] boxes = GameObject.FindGameObjectsWithTag("Box");
        for (int i = 0; i < boxes.Length; i++)
        {
            if (i < lastStep.boxPositions.Count)
            {
                boxes[i].transform.position = lastStep.boxPositions[i];
            }
        }
    }

   
    private void LoadSaveData()
    {
        
        if (PlayerPrefs.HasKey(SaveKey_MaxUnlockedLevel))
        {
            maxUnlockedLevel = PlayerPrefs.GetInt(SaveKey_MaxUnlockedLevel);
            Debug.Log($"【LevelManager】读取存档成功！已解锁到第 {maxUnlockedLevel} 关");
        }
        else
        {
            maxUnlockedLevel = 1;
            Debug.Log($"【LevelManager】没有找到存档，默认解锁第1关");
        }
    }

  
    private void SaveProgress()
    {
        int currentLevelNumber = currentLevelIndex + 1;
        Debug.Log($"【LevelManager】准备保存进度：当前关卡是第 {currentLevelNumber} 关，已解锁到第 {maxUnlockedLevel} 关");

        
        if (currentLevelNumber >= maxUnlockedLevel)
        {
            int newUnlockedLevel = currentLevelNumber + 1;
            
            newUnlockedLevel = Mathf.Min(newUnlockedLevel, levelFiles.Length);

            maxUnlockedLevel = newUnlockedLevel;
            PlayerPrefs.SetInt(SaveKey_MaxUnlockedLevel, maxUnlockedLevel);
            PlayerPrefs.Save(); 

            Debug.Log($"【LevelManager】保存进度成功！现在已解锁到第 {maxUnlockedLevel} 关");
        }
        else
        {
            Debug.Log($"【LevelManager】当前关卡 {currentLevelNumber} 小于已解锁关卡 {maxUnlockedLevel}，不需要更新进度");
        }
    }

    
    public int GetMaxUnlockedLevel()
    {
        Debug.Log($"【LevelManager】GetMaxUnlockedLevel() 被调用，返回 {maxUnlockedLevel}");
        return maxUnlockedLevel;
    }

    // ---------------------- 关卡加载 ----------------------
    public void LoadLevelFromJSON(TextAsset jsonFile)
    {
        if (jsonFile == null) return;
        currentLevelData = JsonUtility.FromJson<LevelData>(jsonFile.text);
        GenerateLevelFromData();
    }

    
    public void LoadLevelByIndex(int index)
    {
        if (levelFiles == null || levelFiles.Length == 0)
        {
            Debug.LogError("【LevelManager】LoadLevelByIndex 失败：levelFiles数组是空的！");
            return;
        }

        int levelNumber = index + 1;
        Debug.Log($"【LevelManager】LoadLevelByIndex 被调用，索引：{index}，关卡号：{levelNumber}，已解锁到：{maxUnlockedLevel}");

        // 【修复8】关卡锁逻辑（加调试）
        if (levelNumber > maxUnlockedLevel)
        {
            Debug.LogWarning($"【LevelManager】第 {levelNumber} 关未解锁！已解锁到第 {maxUnlockedLevel} 关");
            if (uiManager != null)
            {
                uiManager.ShowTip("请先通关前一关解锁！");
            }
            return;
        }

        if (index < 0 || index >= levelFiles.Length)
        {
            Debug.LogError($"【LevelManager】LoadLevelByIndex 失败：索引 {index} 超出范围！");
            return;
        }

        currentLevelIndex = index;
        Debug.Log($"【LevelManager】正在加载第 {currentLevelIndex + 1} 关...");
        LoadLevelFromJSON(levelFiles[index]);
    }

    public void LoadLevelFromData(LevelData data)
    {
        currentLevelData = data;
        GenerateLevelFromData();
    }

    // 【核心修复】NextLevel（加详细调试）
    public void NextLevel()
    {
        Debug.Log($"【LevelManager】NextLevel() 被调用，当前关卡索引：{currentLevelIndex}");

        // 【修复9】先保存进度，不管有没有下一关都保存
        SaveProgress();

        // 检查是否有下一关
        if (currentLevelIndex < levelFiles.Length - 1)
        {
            currentLevelIndex++;
            Debug.Log($"【LevelManager】有下一关，加载第 {currentLevelIndex + 1} 关...");
            LoadLevelByIndex(currentLevelIndex);
        }
        else
        {
            Debug.Log("【LevelManager】没有下一关了，显示全部通关！");
            if (uiManager != null)
            {
                uiManager.ShowAllClear();
            }
        }
    }
    
    public bool IsPositionInLevelBounds(Vector2 worldPos)
    {
        // 关卡未加载，直接返回false，不让移动
        if (currentLevelWidth == 0 || currentLevelHeight == 0)
        {
            return false;
        }

        // 把世界坐标，转换回关卡的格子索引（和生成关卡时的坐标逻辑完全对应）
        float gridX = worldPos.x + (currentLevelWidth / 2f);
        float gridY = (-worldPos.y) + (currentLevelHeight / 2f);

        // 格子索引必须是整数，且在 0 ≤ x < 宽度、0 ≤ y < 高度 的范围内
        int x = Mathf.RoundToInt(gridX);
        int y = Mathf.RoundToInt(gridY);

        bool isInBounds = x >= 0 && x < currentLevelWidth && y >= 0 && y < currentLevelHeight;
        return isInBounds;
    }
    public void RestartLevel()
    {
        Debug.Log($"【LevelManager】RestartLevel() 被调用，重启第 {currentLevelIndex + 1} 关");
        ClearLevel(true);
        GenerateLevelFromData();
        if (player != null)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            pc.canMove = true;
            pc.isMoving = false;
        }
    }

    // ---------------------- 清空关卡 ----------------------
    public void ClearLevel(bool force = false)
    {
        if (!force && isGenerating) return;

        GameObject[] allObjects = FindObjectsOfType<GameObject>(true);
        int deleteCount = 0;
        foreach (var obj in allObjects)
        {
            bool isLevelObject =
                obj.CompareTag("Wall") || obj.CompareTag("Box") ||
                obj.CompareTag("Target") || obj.CompareTag("Player");

            if (isLevelObject)
            {
                deleteCount++;
                if (Application.isPlaying)
                    Destroy(obj);
                else
                    DestroyImmediate(obj);
            }
        }

        if (deleteCount > 0)
        {
            Debug.Log($"【LevelManager】清空了 {deleteCount} 个关卡物体");
        }

        stepHistory.Clear();
        player = null;
    }

    // ---------------------- 关卡生成 ----------------------
    private void GenerateLevelFromData()
    {
        Debug.Log("【LevelManager】开始生成关卡场景...");
        isGenerating = false;
        isGenerating = true;

        ClearLevel(true);

        if (currentLevelData == null)
        {
            Debug.LogError("【LevelManager】生成失败：currentLevelData是空的！");
            isGenerating = false;
            return;
        }
        currentLevelWidth = currentLevelData.width;
        currentLevelHeight = currentLevelData.height;
        Debug.Log($"【LevelManager】当前关卡尺寸：宽{currentLevelWidth}，高{currentLevelHeight}，边界判断已生效");

        int spawnCount = 0;
        for (int y = 0; y < currentLevelData.height; y++)
        {
            for (int x = 0; x < currentLevelData.width; x++)
            {
                Vector3 pos = new Vector3(x - currentLevelData.width / 2f, -y + currentLevelData.height / 2f, 0);
                int cell = currentLevelData.GetCell(x, y);
                GameObject spawnObj = null;

                switch (cell)
                {
                    case 1:
                        spawnObj = Instantiate(wallPrefab, pos, Quaternion.identity);
                        spawnObj.tag = "Wall";
                        spawnCount++;
                        break;
                    case 2:
                        spawnObj = Instantiate(playerPrefab, pos, Quaternion.identity);
                        spawnObj.tag = "Player";
                        player = spawnObj;
                        spawnCount++;
                        break;
                    case 3:
                        spawnObj = Instantiate(boxPrefab, pos, Quaternion.identity);
                        spawnObj.tag = "Box";
                        spawnCount++;
                        break;
                    case 4:
                        spawnObj = Instantiate(targetPrefab, pos, Quaternion.identity);
                        spawnObj.tag = "Target";
                        spawnCount++;
                        break;
                }
            }
        }

        Debug.Log($"【LevelManager】生成完成！共生成 {spawnCount} 个物体");

        RecordStep();

        if (player != null)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            pc.canMove = true;
            pc.isMoving = false;
        }
        if (uiManager != null)
        {
            uiManager.UpdateLevelText(currentLevelIndex + 1);
        }

        isGenerating = false;
        Debug.Log("【LevelManager】关卡生成流程全部完成！");
    }

    // ---------------------- 【核心修复】CheckWin（加详细调试） ----------------------
    public void CheckWin()
    {
        GameObject[] boxes = GameObject.FindGameObjectsWithTag("Box");
        GameObject[] targets = GameObject.FindGameObjectsWithTag("Target");
        int count = 0;

        foreach (var b in boxes)
            foreach (var t in targets)
                if (Vector2.Distance(b.transform.position, t.transform.position) < 0.1f) { count++; break; }

        if (count == boxes.Length && count == targets.Length)
        {
            Debug.Log("【LevelManager】恭喜通关！准备保存进度...");

            // 【修复10】通关后立即保存进度
            SaveProgress();

            // 锁定玩家移动
            if (player != null)
            {
                PlayerController pc = player.GetComponent<PlayerController>();
                pc.canMove = false;
                pc.isMoving = false;
            }
            if (uiManager != null)
            {
                uiManager.ShowWinPanel();
            }
        }
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
        {
            ClearLevel(true);
        }
    }
}