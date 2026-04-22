using UnityEditor;
using UnityEngine;
using System.IO;
using System.Collections.Generic;

// 编辑器编辑历史记录
[System.Serializable]
public class EditorStepData
{
    public int[] cells;
}

public class PushBoxLevelEditor : EditorWindow
{
    private LevelData currentLevel;
    private int selectedTool = 0;
    private string[] toolNames = { "空地", "墙壁", "玩家", "箱子", "终点" };
    private float cellSize = 50f;
    private Vector2 scrollPos;

    private List<EditorStepData> editHistory = new List<EditorStepData>();
    private int historyIndex = -1;
    private const int maxHistoryCount = 50;

    private bool isDragging = false;
    private Vector2Int? selectionStart = null;
    private Vector2Int? selectionEnd = null;

    private LevelSettings levelSettings;
    private string currentFilePath = "";

    [MenuItem("Tools/推箱子关卡编辑器")]
    public static void ShowWindow()
    {
        GetWindow<PushBoxLevelEditor>("推箱子关卡编辑器");
    }

    private void OnEnable()
    {
        string[] guids = AssetDatabase.FindAssets("t:LevelSettings");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            levelSettings = AssetDatabase.LoadAssetAtPath<LevelSettings>(path);
            if (levelSettings != null)
            {
                cellSize = levelSettings.editorCellSize;
            }
        }

        if (currentLevel == null)
        {
            NewLevel(10, 8);
        }
    }

    private void OnGUI()
    {
        // 1. 顶部工具栏
        EditorGUILayout.BeginHorizontal("box");
        if (GUILayout.Button("新建关卡", GUILayout.Width(100)))
        {
            LevelSizeWindow.ShowWindow(10, 8, NewLevel);
        }
        if (GUILayout.Button("保存", GUILayout.Width(80))) SaveLevel();
        if (GUILayout.Button("另存为...", GUILayout.Width(100))) SaveLevelAs();
        if (GUILayout.Button("加载关卡", GUILayout.Width(100))) LoadLevel();
        if (GUILayout.Button("清空场景物体", GUILayout.Width(120))) ClearSceneObjects();
        if (GUILayout.Button("在场景生成", GUILayout.Width(120))) GenerateLevelInScene();
        EditorGUILayout.EndHorizontal();

        // 2. 当前文件路径提示
        if (!string.IsNullOrEmpty(currentFilePath))
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox($"当前文件：{Path.GetFileName(currentFilePath)}", MessageType.Info);
        }
        else
        {
            EditorGUILayout.Space(5);
            EditorGUILayout.HelpBox("当前是新建关卡，未保存到文件", MessageType.Warning);
        }

        // 3. 编辑工具栏
        EditorGUILayout.BeginHorizontal("box");
        if (GUILayout.Button("一键清空关卡", GUILayout.Width(120))) ClearCurrentLevel();
        if (GUILayout.Button("水平镜像", GUILayout.Width(100))) FlipLevelHorizontal();
        if (GUILayout.Button("垂直镜像", GUILayout.Width(100))) FlipLevelVertical();
        EditorGUILayout.Space(20);
        if (GUILayout.Button("撤销 (Ctrl+Z)", GUILayout.Width(120))) UndoEdit();
        if (GUILayout.Button("重做 (Ctrl+Y)", GUILayout.Width(120))) RedoEdit();
        EditorGUILayout.EndHorizontal();

        // 4. 工具选择栏
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("选择编辑工具：", EditorStyles.boldLabel);
        selectedTool = GUILayout.Toolbar(selectedTool, toolNames);

        // 5. 关卡信息显示
        EditorGUILayout.Space(10);
        if (currentLevel != null)
        {
            (int playerCount, int boxCount, int targetCount) = CountLevelElements(currentLevel);
            EditorGUILayout.LabelField($"当前关卡尺寸：{currentLevel.width} × {currentLevel.height} | 玩家：{playerCount} | 箱子：{boxCount} | 终点：{targetCount} | 历史步数：{historyIndex + 1}/{editHistory.Count}");
        }

        // 6. 网格编辑区域（用ScrollView）
        EditorGUILayout.Space(10);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        if (currentLevel != null)
        {
            float gridWidth = currentLevel.width * cellSize;
            float gridHeight = currentLevel.height * cellSize;
            Rect gridRect = GUILayoutUtility.GetRect(gridWidth, gridHeight);

            Event e = Event.current;
            Vector2 mousePos = e.mousePosition;
            int mouseX = Mathf.FloorToInt((mousePos.x - gridRect.x) / cellSize);
            int mouseY = Mathf.FloorToInt((mousePos.y - gridRect.y) / cellSize);
            bool isMouseInGrid = mouseX >= 0 && mouseX < currentLevel.width && mouseY >= 0 && mouseY < currentLevel.height;

            // 绘制网格
            for (int y = 0; y < currentLevel.height; y++)
            {
                for (int x = 0; x < currentLevel.width; x++)
                {
                    Rect cellRect = new Rect(
                        gridRect.x + x * cellSize,
                        gridRect.y + y * cellSize,
                        cellSize,
                        cellSize
                    );

                    int cellValue = currentLevel.GetCell(x, y);
                    Color cellColor = GetToolColor(cellValue);
                    EditorGUI.DrawRect(cellRect, cellColor);

                    EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.y, cellRect.width, 1), Color.black);
                    EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.y, 1, cellRect.height), Color.black);
                    EditorGUI.DrawRect(new Rect(cellRect.x, cellRect.yMax - 1, cellRect.width, 1), Color.black);
                    EditorGUI.DrawRect(new Rect(cellRect.xMax - 1, cellRect.y, 1, cellRect.height), Color.black);
                }
            }

            // 绘制选框
            if (selectionStart.HasValue && selectionEnd.HasValue)
            {
                int minX = Mathf.Min(selectionStart.Value.x, selectionEnd.Value.x);
                int maxX = Mathf.Max(selectionStart.Value.x, selectionEnd.Value.x);
                int minY = Mathf.Min(selectionStart.Value.y, selectionEnd.Value.y);
                int maxY = Mathf.Max(selectionStart.Value.y, selectionEnd.Value.y);

                Rect selectionRect = new Rect(
                    gridRect.x + minX * cellSize,
                    gridRect.y + minY * cellSize,
                    (maxX - minX + 1) * cellSize,
                    (maxY - minY + 1) * cellSize
                );
                EditorGUI.DrawRect(selectionRect, new Color(0, 1, 0, 0.3f));
            }

            // 处理鼠标事件
            if (e.type == EventType.MouseDown && e.button == 0 && isMouseInGrid)
            {
                isDragging = true;
                selectionStart = new Vector2Int(mouseX, mouseY);
                selectionEnd = selectionStart;
                RecordEditHistory();
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && e.button == 0 && isDragging)
            {
                if (isMouseInGrid)
                {
                    selectionEnd = new Vector2Int(mouseX, mouseY);
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && isDragging)
            {
                isDragging = false;
                if (selectionStart.HasValue && selectionEnd.HasValue)
                {
                    int minX = Mathf.Min(selectionStart.Value.x, selectionEnd.Value.x);
                    int maxX = Mathf.Max(selectionStart.Value.x, selectionEnd.Value.x);
                    int minY = Mathf.Min(selectionStart.Value.y, selectionEnd.Value.y);
                    int maxY = Mathf.Max(selectionStart.Value.y, selectionEnd.Value.y);

                    for (int y = minY; y <= maxY; y++)
                    {
                        for (int x = minX; x <= maxX; x++)
                        {
                            currentLevel.SetCell(x, y, selectedTool);
                        }
                    }
                }
                selectionStart = null;
                selectionEnd = null;
                e.Use();
                Repaint();
            }

            // 处理键盘快捷键
            if (e.type == EventType.KeyDown)
            {
                if (e.control && e.keyCode == KeyCode.Z)
                {
                    UndoEdit();
                    e.Use();
                }
                else if (e.control && e.keyCode == KeyCode.Y)
                {
                    RedoEdit();
                    e.Use();
                }
                else if (e.control && e.keyCode == KeyCode.S)
                {
                    SaveLevel();
                    e.Use();
                }
            }
        }
        EditorGUILayout.EndScrollView(); 
    }

    // ---------------------- 工具方法 ----------------------
    private Color GetToolColor(int toolIndex)
    {
        if (levelSettings != null)
        {
            switch (toolIndex)
            {
                case 0: return levelSettings.emptyColor;
                case 1: return levelSettings.wallColor;
                case 2: return levelSettings.playerColor;
                case 3: return levelSettings.boxColor;
                case 4: return levelSettings.targetColor;
            }
        }
        Color[] defaultColors = { Color.white, Color.gray, Color.blue, Color.yellow, Color.green };
        return defaultColors[Mathf.Clamp(toolIndex, 0, 4)];
    }

    // ---------------------- 编辑历史 ----------------------
    private void RecordEditHistory()
    {
        if (historyIndex < editHistory.Count - 1)
        {
            editHistory.RemoveRange(historyIndex + 1, editHistory.Count - historyIndex - 1);
        }

        EditorStepData newStep = new EditorStepData();
        newStep.cells = (int[])currentLevel.cells.Clone();
        editHistory.Add(newStep);

        if (editHistory.Count > maxHistoryCount)
        {
            editHistory.RemoveAt(0);
        }
        else
        {
            historyIndex++;
        }
    }

    private void UndoEdit()
    {
        if (historyIndex > 0)
        {
            historyIndex--;
            currentLevel.cells = (int[])editHistory[historyIndex].cells.Clone();
            Repaint();
        }
    }

    private void RedoEdit()
    {
        if (historyIndex < editHistory.Count - 1)
        {
            historyIndex++;
            currentLevel.cells = (int[])editHistory[historyIndex].cells.Clone();
            Repaint();
        }
    }

    // ---------------------- 关卡操作 ----------------------
    private void ClearCurrentLevel()
    {
        if (currentLevel == null) return;
        RecordEditHistory();
        for (int i = 0; i < currentLevel.cells.Length; i++)
        {
            currentLevel.cells[i] = 0;
        }
        Repaint();
    }

    private void FlipLevelHorizontal()
    {
        if (currentLevel == null) return;
        RecordEditHistory();
        int[] newCells = new int[currentLevel.cells.Length];
        for (int y = 0; y < currentLevel.height; y++)
        {
            for (int x = 0; x < currentLevel.width; x++)
            {
                int newX = currentLevel.width - 1 - x;
                newCells[y * currentLevel.width + newX] = currentLevel.GetCell(x, y);
            }
        }
        currentLevel.cells = newCells;
        Repaint();
    }

    private void FlipLevelVertical()
    {
        if (currentLevel == null) return;
        RecordEditHistory();
        int[] newCells = new int[currentLevel.cells.Length];
        for (int y = 0; y < currentLevel.height; y++)
        {
            for (int x = 0; x < currentLevel.width; x++)
            {
                int newY = currentLevel.height - 1 - y;
                newCells[newY * currentLevel.width + x] = currentLevel.GetCell(x, y);
            }
        }
        currentLevel.cells = newCells;
        Repaint();
    }

    // ---------------------- 保存/加载逻辑 ----------------------
    private (int playerCount, int boxCount, int targetCount) CountLevelElements(LevelData data)
    {
        int player = 0, box = 0, target = 0;
        foreach (int cell in data.cells)
        {
            switch (cell)
            {
                case 2: player++; break;
                case 3: box++; break;
                case 4: target++; break;
            }
        }
        return (player, box, target);
    }

    private bool CheckLevelValid(LevelData data, out string errorMsg)
    {
        var (playerCount, boxCount, targetCount) = CountLevelElements(data);
        errorMsg = "";

        if (playerCount != 1)
        {
            errorMsg = $"玩家数量必须为1，当前有{playerCount}个！";
            return false;
        }
        if (boxCount != targetCount)
        {
            errorMsg = $"箱子数量({boxCount})和终点数量({targetCount})必须相等！";
            return false;
        }
        if (boxCount < 1)
        {
            errorMsg = "关卡至少要有1个箱子和1个终点！";
            return false;
        }
        return true;
    }

    private void SaveLevel()
    {
        if (currentLevel == null) return;

        if (!CheckLevelValid(currentLevel, out string errorMsg))
        {
            EditorUtility.DisplayDialog("关卡不合法", errorMsg, "修改后重试");
            return;
        }

        if (!string.IsNullOrEmpty(currentFilePath))
        {
            string json = JsonUtility.ToJson(currentLevel, true);
            File.WriteAllText(currentFilePath, json);
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("成功", $"已覆盖保存：{Path.GetFileName(currentFilePath)}", "确定");
            return;
        }

        SaveLevelAs();
    }

    private void SaveLevelAs()
    {
        if (currentLevel == null) return;

        if (!CheckLevelValid(currentLevel, out string errorMsg))
        {
            EditorUtility.DisplayDialog("关卡不合法", errorMsg, "修改后重试");
            return;
        }

        string defaultName = string.IsNullOrEmpty(currentFilePath) ? "Level_1.json" : Path.GetFileName(currentFilePath);
        string path = EditorUtility.SaveFilePanel(
            "另存为推箱子关卡",
            Application.dataPath,
            defaultName,
            "json"
        );

        if (!string.IsNullOrEmpty(path))
        {
            string json = JsonUtility.ToJson(currentLevel, true);
            File.WriteAllText(path, json);
            AssetDatabase.Refresh();
            currentFilePath = path;
            EditorUtility.DisplayDialog("成功", $"关卡已保存为：{Path.GetFileName(path)}", "确定");
        }
    }

    private void LoadLevel()
    {
        string path = EditorUtility.OpenFilePanel(
            "加载推箱子关卡",
            Application.dataPath,
            "json"
        );

        if (!string.IsNullOrEmpty(path))
        {
            string json = File.ReadAllText(path);
            currentLevel = JsonUtility.FromJson<LevelData>(json);
            currentFilePath = path;
            editHistory.Clear();
            historyIndex = -1;
            RecordEditHistory();
            Repaint();
            EditorUtility.DisplayDialog("成功", $"已加载：{Path.GetFileName(path)}", "确定");
        }
    }

    private void NewLevel(int width, int height)
    {
        currentLevel = new LevelData(width, height);
        currentFilePath = "";
        editHistory.Clear();
        historyIndex = -1;
        RecordEditHistory();
        Repaint();
    }

    private void ClearSceneObjects()
    {
        LevelManager levelManager = FindObjectOfType<LevelManager>();
        if (levelManager != null)
        {
            levelManager.ClearLevel(true);
            EditorUtility.DisplayDialog("成功", "场景物体已清空！", "确定");
        }
        else
        {
            GameObject[] allObjects = FindObjectsOfType<GameObject>();
            foreach (var obj in allObjects)
            {
                if (obj.name.Contains("(Clone)"))
                {
                    DestroyImmediate(obj);
                }
            }
            EditorUtility.DisplayDialog("成功", "场景克隆物体已清空！", "确定");
        }
    }

    private void GenerateLevelInScene()
    {
        if (currentLevel == null)
        {
            EditorUtility.DisplayDialog("错误", "请先新建或加载一个关卡！", "确定");
            return;
        }

        if (!CheckLevelValid(currentLevel, out string errorMsg))
        {
            EditorUtility.DisplayDialog("关卡不合法", errorMsg, "修改后重试");
            return;
        }

        LevelManager levelManager = FindObjectOfType<LevelManager>();
        if (levelManager == null)
        {
            EditorUtility.DisplayDialog("错误", "场景里没有找到LevelManager！请先确保场景里有GameManager物体。", "确定");
            return;
        }

        levelManager.ClearLevel(true);
        levelManager.LoadLevelFromData(currentLevel);
        EditorUtility.DisplayDialog("成功", "关卡已在场景生成！点击播放即可测试。", "确定");
    }
}

// ---------------------- 辅助窗口 ----------------------
public class LevelSizeWindow : EditorWindow
{
    private int levelWidth;
    private int levelHeight;
    private System.Action<int, int> onConfirm;

    public static void ShowWindow(int defaultW, int defaultH, System.Action<int, int> onConfirm)
    {
        LevelSizeWindow window = GetWindow<LevelSizeWindow>("新建关卡");
        window.levelWidth = defaultW;
        window.levelHeight = defaultH;
        window.onConfirm = onConfirm;
        window.ShowModal();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(10);
        levelWidth = EditorGUILayout.IntField("关卡宽度（格子数）：", levelWidth);
        levelHeight = EditorGUILayout.IntField("关卡高度（格子数）：", levelHeight);
        levelWidth = Mathf.Max(1, levelWidth);
        levelHeight = Mathf.Max(1, levelHeight);

        EditorGUILayout.Space(20);
        if (GUILayout.Button("确定", GUILayout.Height(30)))
        {
            onConfirm?.Invoke(levelWidth, levelHeight);
            Close();
        }
    }
}