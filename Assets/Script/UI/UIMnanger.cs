
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("UI引用")]
    public GameObject startPanel;
    public GameObject winPanel;
    public GameObject levelSelectPanel;
    public Text levelText;
    public Text winText;
    public Text tipText;

    [Header("选关界面配置")]
    public Transform levelButtonContent;
    public GameObject levelButtonPrefab;

    public LevelManager levelManager;

    private bool gameStarted = false;
    private bool inLevelSelect = false;

    private void Start()
    {
        Debug.Log("【UIManager】Start() 执行了！");

        // 初始化UI状态
        startPanel.SetActive(true);
        levelSelectPanel.SetActive(false);
        winPanel.SetActive(false);
        if (levelText != null) levelText.gameObject.SetActive(false);
        if (tipText != null) tipText.gameObject.SetActive(false);
        gameStarted = false;
        inLevelSelect = false;

        // 释放UI焦点，避免拦截输入
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        Debug.Log("【UIManager】启动完成！开始面板已显示，等待玩家按任意键...");
    }

    private void Update()
    {
        // 调试日志：检测所有关键按键
        if (Input.GetKeyDown(KeyCode.Space))
        {
            Debug.Log($"【UIManager】检测到空格键按下！当前状态：gameStarted={gameStarted}，inLevelSelect={inLevelSelect}，winPanel.active={winPanel.activeSelf}");
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Debug.Log($"【UIManager】检测到ESC键按下！当前状态：gameStarted={gameStarted}，inLevelSelect={inLevelSelect}，winPanel.active={winPanel.activeSelf}");
        }

        // 状态1：开始界面，按任意键（包括空格）进入选关界面
        if (!gameStarted && !inLevelSelect && startPanel.activeSelf)
        {
            if (Input.anyKeyDown && (Input.GetMouseButtonDown(0) || Input.inputString != ""))
            {
                Debug.Log("【UIManager】检测到按键，进入选关界面！");
                EnterLevelSelect();
            }
        }
        // 状态2：选关界面，按ESC返回开始界面
        else if (inLevelSelect)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ExitLevelSelect();
            }
        }
        // 状态3：胜利界面
        else if (winPanel.activeSelf)
        {
            
            if (Input.GetKeyDown(KeyCode.Space))
            {
                Debug.Log("【UIManager】胜利界面按下空格，进入下一关！");
                winPanel.SetActive(false);
                if (levelManager != null)
                {
                    levelManager.NextLevel();
                }
            }
            
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                Debug.Log("【UIManager】胜利界面按下ESC，返回选关界面！");
                ReturnToLevelSelect();
            }
            
            else if (Input.GetKeyDown(KeyCode.R))
            {
                Debug.Log("【UIManager】胜利界面按下R，重启关卡");
                if (levelManager != null) levelManager.RestartLevel();
                winPanel.SetActive(false);
            }
        }
    }

    // ---------------------- 选关界面核心方法 ----------------------
    private void EnterLevelSelect()
    {
        if (levelText != null) levelText.gameObject.SetActive(false);
        startPanel.SetActive(false);
        levelSelectPanel.SetActive(true);
        inLevelSelect = true;

        GenerateLevelButtons();
        Debug.Log("【UIManager】已进入选关界面");
    }

    private void ExitLevelSelect()
    {
        if (levelText != null) levelText.gameObject.SetActive(false);
        levelSelectPanel.SetActive(false);
        startPanel.SetActive(true);
        inLevelSelect = false;

        ClearLevelButtons();
        Debug.Log("【UIManager】已返回开始界面");
    }

    private void GenerateLevelButtons()
    {
        ClearLevelButtons();

        if (levelManager == null || levelManager.levelFiles == null)
        {
            Debug.LogError("【UIManager】错误：levelManager或levelFiles是空的！");
            return;
        }

        int maxUnlocked = levelManager.GetMaxUnlockedLevel();
        int totalLevelCount = levelManager.levelFiles.Length;
        Debug.Log($"【UIManager】开始生成 {totalLevelCount} 个关卡按钮，已解锁到第 {maxUnlocked} 关");

        for (int i = 0; i < totalLevelCount; i++)
        {
            int currentLevelIndex = i;
            int currentLevelNumber = i + 1;

            GameObject buttonObj = Instantiate(levelButtonPrefab, levelButtonContent);
            buttonObj.name = $"LevelButton_{currentLevelNumber}";

            Text buttonText = buttonObj.GetComponentInChildren<Text>();
            if (buttonText != null)
            {
                buttonText.text = $"关卡 {currentLevelNumber}";
            }

            Button button = buttonObj.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveAllListeners();

                if (currentLevelNumber > maxUnlocked)
                {
                    button.interactable = false;
                    if (buttonText != null)
                    {
                        buttonText.color = Color.gray;
                        buttonText.text = $"关卡 {currentLevelNumber} (未解锁)";
                    }
                }
                else
                {
                    button.interactable = true;
                    if (buttonText != null) buttonText.color = Color.white;
                    button.onClick.AddListener(() => OnLevelButtonClicked(currentLevelIndex));
                }
            }
        }

        Debug.Log($"【UIManager】按钮生成完成！共生成 {totalLevelCount} 个按钮");
    }

    private void ClearLevelButtons()
    {
        if (levelButtonContent != null)
        {
            foreach (Transform child in levelButtonContent)
            {
                Destroy(child.gameObject);
            }
        }
    }

    private void OnLevelButtonClicked(int levelIndex)
    {
        int levelNumber = levelIndex + 1;
        Debug.Log($"【UIManager】点击了关卡 {levelNumber}，开始加载...");

        levelSelectPanel.SetActive(false);
        inLevelSelect = false;

        if (levelText != null)
        {
            levelText.gameObject.SetActive(true);
            UpdateLevelText(levelNumber);
        }

        if (levelManager != null)
        {
            levelManager.LoadLevelByIndex(levelIndex);
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            PlayerController pc = player.GetComponent<PlayerController>();
            pc.canMove = true;
            pc.isMoving = false;
        }

        gameStarted = true;
        Debug.Log($"【UIManager】关卡 {levelNumber} 加载完成！");
    }

    public void ReturnToLevelSelect()
    {
        winPanel.SetActive(false);
        if (levelManager != null)
        {
            levelManager.ClearLevel(true);
        }
        EnterLevelSelect();
        gameStarted = false;
    }

    // ---------------------- 通用UI方法 ----------------------
    public void ShowTip(string msg)
    {
        StopAllCoroutines();
        if (tipText != null)
        {
            tipText.text = msg;
            tipText.gameObject.SetActive(true);
            Invoke(nameof(HideTip), 2f);
        }
    }

    private void HideTip()
    {
        if (tipText != null)
        {
            tipText.gameObject.SetActive(false);
        }
    }

    public void UpdateLevelText(int level)
    {
        if (levelText != null)
        {
            levelText.text = $"关卡 {level}";
            if (gameStarted || winPanel.activeSelf)
            {
                levelText.gameObject.SetActive(true);
            }
        }
    }

    // 更新胜利面板提示文字
    public void ShowWinPanel()
    {
        winPanel.SetActive(true);
        if (winText != null) winText.text = "恭喜通关！按空格下一关，按ESC回选关，按R重启";
        if (levelText != null) levelText.gameObject.SetActive(true);
    }

    public void ShowAllClear()
    {
        winPanel.SetActive(true);
        if (winText != null) winText.text = "全部通关！按ESC回选关";
        if (levelText != null) levelText.gameObject.SetActive(true);
    }
}