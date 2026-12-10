using System.Collections.Generic;
using UnityEngine;
using 海市.核心;

/// <summary>
/// 唯一的表现层入口：只在 Play 时把规则层自测结果打到 Console。
/// 配色约定：红字只代表需要动手处理的事，通过项一律普通日志。
/// 所以这里只对以"失败"开头的行用 LogError——包括最后的"失败 N 条"汇总。
/// </summary>
public class 测试入口 : MonoBehaviour
{
    private void Start()
    {
        打印(自测回合状态机.运行());
        打印(自测编译.运行());
    }

    private static void 打印(IReadOnlyList<string> 行集)
    {
        foreach (var 一行 in 行集)
        {
            if (一行.StartsWith("失败"))
                Debug.LogError(一行);
            else
                Debug.Log(一行);
        }
    }
}
