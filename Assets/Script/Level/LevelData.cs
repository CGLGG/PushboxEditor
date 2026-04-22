using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class LevelData
{
    public int width;   // 关卡宽度（格子数）
    public int height;  // 关卡高度（格子数）
    public int[] cells; // 格子数据数组：0=空地 1=墙壁 2=玩家 3=箱子 4=终点

    // 构造函数：新建关卡时初始化
    public LevelData(int w, int h)
    {
        width = w;
        height = h;
        cells = new int[w * h]; // 默认全是空地（0）
    }

    // 获取指定格子的类型
    public int GetCell(int x, int y)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return 1; // 越界默认是墙
        return cells[y * width + x];
    }

    // 设置指定格子的类型
    public void SetCell(int x, int y, int value)
    {
        if (x < 0 || x >= width || y < 0 || y >= height) return;
        cells[y * width + x] = value;
    }
}