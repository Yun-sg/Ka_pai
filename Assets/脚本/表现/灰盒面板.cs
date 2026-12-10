using System;
using UnityEngine;
using 海市.核心;

/// <summary>
/// 第 3 周的验收台（灰盒）。只做三件事：
/// 把状态机的只读状态摊在屏幕上、把四个命令原样转发给它、把返回的 确认结果 原样打印出来。
///
/// 两条硬规矩：
/// 1. 这里不推断任何状态。屏幕上每个数字都直接来自 回合状态机 的公开属性，
///    不出现"能不能出牌""该结束了"这类自己算出来的结论。
/// 2. 四个主按钮在任何阶段都不禁用。终局之后还要能点，才能看见"战斗已结束"这条返回。
///    按钮一置灰，错误路径就被藏起来了，这个灰盒就白做。
///
/// 用完即弃：第 9 周编译器上线后，删掉本文件与 Assets/场景/灰盒.unity 即可。
/// </summary>
public sealed class 灰盒面板 : MonoBehaviour
{
    // 一场战斗一个实例。禁止 static、禁止单例：重进场景就是重新开局，不跨场留残留。
    private 回合状态机 机;

    private string 最近操作 = "（还没操作）";
    private GUIStyle 大字;
    private GUIStyle 小字;

    private void Awake()
    {
        重新开局();
    }

    private void 重新开局()
    {
        机 = new 回合状态机();
        机.开局();
        最近操作 = "（已开局）";
    }

    private void OnGUI()
    {
        准备样式();

        GUILayout.BeginArea(new Rect(24, 24, 660, 660), GUI.skin.box);

        GUILayout.Label("《海市：牌灵纪元》 第 3 周 · 回合状态机验收台", 大字);
        GUILayout.Space(10);

        // 只读状态：四个值全部来自 回合状态机 的属性，没有任何推导
        GUILayout.Label($"阶段 {机.阶段}     轮次 {机.轮次}     已确认 {机.已确认人数}/2     版本 {机.当前版本}", 大字);
        GUILayout.Space(14);

        画玩家按钮(玩家位.甲);
        画玩家按钮(玩家位.乙);

        GUILayout.Space(16);
        GUILayout.Label("调试", 大字);
        画调试按钮();

        GUILayout.Space(16);
        GUILayout.Label("最近一次操作", 大字);
        GUILayout.Label("  " + 最近操作, 小字);

        GUILayout.Space(12);
        GUILayout.Label($"事件（共 {机.事件.Count} 条，只显示最后 8 条）", 大字);
        int 起点 = Math.Max(0, 机.事件.Count - 8);
        for (int i = 起点; i < 机.事件.Count; i++)
            GUILayout.Label("  " + 机.事件[i], 小字);

        GUILayout.EndArea();
    }

    private void 画玩家按钮(玩家位 玩家)
    {
        string 名 = 玩家 == 玩家位.甲 ? "甲" : "乙";

        GUILayout.BeginHorizontal();
        GUILayout.Label(名, 大字, GUILayout.Width(30));

        if (GUILayout.Button($"{名} 确认", GUILayout.Height(36)))
        {
            // 先取版本再发命令，模拟"玩家看到那一刻的版本"。故意留着这个顺序：
            // 将来接网络时，客户端带的版本号就是它自己看到的那一个，而不是服务端最新的。
            int 版本 = 机.当前版本;
            确认结果 结果 = 机.提交确认(玩家, 版本);
            最近操作 = $"{名} 提交确认（看到版本 {版本}）→ {结果}";
        }

        if (GUILayout.Button($"{名} 取消", GUILayout.Height(36)))
        {
            int 版本 = 机.当前版本;
            确认结果 结果 = 机.取消确认(玩家, 版本);
            最近操作 = $"{名} 取消确认（看到版本 {版本}）→ {结果}";
        }

        GUILayout.EndHorizontal();
    }

    private void 画调试按钮()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("重开", GUILayout.Height(30)))
        {
            重新开局();
            最近操作 = "（已重开，轮次回到 1）";
        }

        if (GUILayout.Button("甲 用旧版本确认", GUILayout.Height(30)))
        {
            int 旧版本 = 机.当前版本 - 1; // 故意慢半拍，专门验证 版本过期 这条路
            确认结果 结果 = 机.提交确认(玩家位.甲, 旧版本);
            最近操作 = $"甲 提交确认（故意用旧版本 {旧版本}）→ {结果}";
        }

        if (GUILayout.Button("甲 胜（进终局）", GUILayout.Height(30)))
        {
            机.结束战斗(玩家位.甲);
            最近操作 = "甲 结束战斗 → 进入终局";
        }

        GUILayout.EndHorizontal();
    }

    private void 准备样式()
    {
        if (大字 != null) return;

        // IMGUI 的默认字体是 Arial，中文可能显示成方块。直接要一个系统中文字体，别赌。
        Font 字体 = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "SimHei", "SimSun", "Arial" }, 18);

        大字 = new GUIStyle(GUI.skin.label) { fontSize = 18, font = 字体 };
        小字 = new GUIStyle(GUI.skin.label) { fontSize = 14, font = 字体 };
        小字.normal.textColor = new Color(0.82f, 0.82f, 0.68f);
    }
}
