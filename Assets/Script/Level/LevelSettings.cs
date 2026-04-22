using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 推箱子游戏配置表：所有硬编码参数都在这里，改参数不用动代码
[CreateAssetMenu(fileName = "LevelSettings", menuName = "推箱子/关卡配置表")]
public class LevelSettings : ScriptableObject
{
    [Header("移动设置")]
    [Tooltip("玩家/箱子移动动画时长（秒）")]
    public float moveDuration = 0.2f;
    [Tooltip("编辑器里每个格子的大小（像素）")]
    public float editorCellSize = 50f;

    [Header("颜色设置")]
    [Tooltip("编辑器里空地的颜色")]
    public Color emptyColor = Color.white;
    [Tooltip("编辑器里墙壁的颜色")]
    public Color wallColor = Color.gray;
    [Tooltip("编辑器里玩家的颜色")]
    public Color playerColor = Color.blue;
    [Tooltip("编辑器里箱子的颜色")]
    public Color boxColor = Color.yellow;
    [Tooltip("编辑器里终点的颜色")]
    public Color targetColor = Color.green;

    [Header("按键设置")]
    [Tooltip("撤销操作的按键")]
    public KeyCode undoKey = KeyCode.Z;
    [Tooltip("重启关卡的按键")]
    public KeyCode restartKey = KeyCode.R;
    [Tooltip("下一关的按键")]
    public KeyCode nextLevelKey = KeyCode.Space;
}