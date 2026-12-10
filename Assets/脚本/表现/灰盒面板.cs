using System.Collections.Generic;
using UnityEngine;
using 海市.核心;

/// <summary>
/// 灰盒验收台。它只有两个职责：把 回合状态机 的数据原样摊在屏幕上、把点击原样转发成命令。
///
/// 三条硬规矩：
/// 1. 这里不推断任何状态。屏幕上每个数字都直接来自公开属性，面板不算"能不能出牌""该不该结束了"。
/// 2. 按钮在任何阶段都不禁用。终局之后还要能点，才能看见"战斗已结束"这条返回。
///    按钮一置灰，错误路径就被藏起来了，这个灰盒就白做。
/// 3. 演示卡组写在这里，不写进规则层。规则层只认"蓝本"这种数据类型，不该知道有任何一张具体的卡。
///
/// 这是测试用的台子，不是正式 UI：没有美术、没有适配、没有动效。正式那套由策划自己搭，本文件可整块删除。
/// </summary>
public sealed class 灰盒面板 : MonoBehaviour
{
    // 一场战斗一个实例。禁止 static、禁止单例：重进场景就是重新开局，不跨场留残留。
    private 回合状态机 机;

    private string 最近操作 = "（还没操作）";
    private Vector2 事件滚动;
    private GUIStyle 大字;
    private GUIStyle 小字;
    private GUIStyle 牌字;

    /// <summary>演示卡组。8 张，够走完开局 4 张 + 轮初 3 张，不会一开局就抽空。</summary>
    private static List<卡牌蓝本> 演示卡组()
    {
        var 火花 = new 卡牌蓝本("火花", 稀有度.F, 耗能: 0,
            new[] { new 效果节点(效果类型.造成伤害, 2) });

        var 打击 = new 卡牌蓝本("打击", 稀有度.F, 耗能: 1,
            new[] { new 效果节点(效果类型.造成伤害, 4) });
        var 护盾 = new 卡牌蓝本("护盾", 稀有度.F, 耗能: 1,
            new[] { new 效果节点(效果类型.获得护甲, 4) });
        var 灵感 = new 卡牌蓝本("灵感", 稀有度.F, 耗能: 0,
            new[] { new 效果节点(效果类型.抽牌, 1) });
        var 召唤 = new 卡牌蓝本("召唤", 稀有度.F, 耗能: 1,
            new[] { new 效果节点(效果类型.生成临时卡, 1, 火花) });
        var 焚尽 = new 卡牌蓝本("焚尽", 稀有度.F, 耗能: 0,
            new[] { new 效果节点(效果类型.造成伤害, 3) },
            词条: new[] { new 词条实例("消耗") });

        return new List<卡牌蓝本>
        {
            打击, 打击, 打击, 护盾, 护盾, 灵感, 召唤, 焚尽,
        };
    }

    private void Awake()
    {
        重新开局();
    }

    private void 重新开局()
    {
        机 = new 回合状态机();
        机.开局(20261211UL, 演示卡组());
        最近操作 = "（已开局，双方各抽 4 张）";
    }

    private void OnGUI()
    {
        准备样式();

        GUILayout.BeginArea(new Rect(16, 16, Screen.width - 32, Screen.height - 32), GUI.skin.box);

        GUILayout.Label("《海市：牌灵纪元》· 灰盒验收台（测试用，非正式 UI）", 大字);
        GUILayout.Space(6);
        GUILayout.Label($"阶段 {机.阶段}    轮次 {机.轮次}    已确认 {机.已确认人数}/2    版本 {机.当前版本}", 大字);

        GUILayout.Space(8);
        画全局按钮();

        GUILayout.Space(10);
        GUILayout.BeginHorizontal();
        画一方(玩家位.甲);
        画一方(玩家位.乙);
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label("最近一次操作：" + 最近操作, 小字);

        GUILayout.Space(8);
        GUILayout.Label($"事件（共 {机.事件.Count} 条）", 大字);
        事件滚动 = GUILayout.BeginScrollView(事件滚动, GUILayout.Height(200));
        for (int i = 0; i < 机.事件.Count; i++)
            GUILayout.Label("  " + 机.事件[i], 小字);
        GUILayout.EndScrollView();

        GUILayout.EndArea();
    }

    private void 画全局按钮()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("重开（种子 20261211）", GUILayout.Height(30)))
        {
            重新开局();
            最近操作 = "（已重开）";
        }

        if (GUILayout.Button("推进 10 秒（双方各回 1 能量）", GUILayout.Height(30)))
        {
            推进结果 结果 = 机.推进时间(玩家位.甲, 10);
            最近操作 = $"推进 10 秒 → {结果}";
        }

        if (GUILayout.Button("甲 胜（进终局）", GUILayout.Height(30)))
        {
            机.结束战斗(玩家位.甲);
            最近操作 = "甲 结束战斗 → 进入终局";
        }

        GUILayout.EndHorizontal();
    }

    private void 画一方(玩家位 玩家)
    {
        string 名 = 玩家 == 玩家位.甲 ? "甲" : "乙";
        战斗数值 数值 = 玩家 == 玩家位.甲 ? 机.甲数值 : 机.乙数值;
        手牌 手 = 玩家 == 玩家位.甲 ? 机.甲手牌 : 机.乙手牌;
        临时卡区 临时 = 玩家 == 玩家位.甲 ? 机.甲临时 : 机.乙临时;

        GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width((Screen.width - 64) / 2));

        GUILayout.Label($"{名}　生命 {数值.生命}/{数值.生命上限}　护甲 {数值.护甲}　能量 {数值.能量}/{战斗数值.能量上限}", 大字);

        // 四个卡堆的张数：玩家要能一眼看出牌去哪了
        string 堆 = 玩家 == 玩家位.甲
            ? $"牌堆 {机.甲牌堆剩余}　弃牌 {机.甲弃牌数}　消耗 {机.甲消耗数}"
            : $"牌堆 {机.乙牌堆剩余}　弃牌 {机.乙弃牌数}　消耗 {机.乙消耗数}";
        GUILayout.Label(堆 + $"　临时 {临时.数量}", 小字);

        GUILayout.Space(4);
        GUILayout.Label($"手牌 {手.数量}/{(玩家 == 玩家位.甲 ? 手牌.上限 : 手牌.上限)}", 小字);

        for (int i = 0; i < 手.数量; i++)
        {
            卡牌实例 卡 = 手.取(i);
            int 下标 = i; // 闭包里要捕获值，不能捕获循环变量
            if (GUILayout.Button($"{卡}　耗能 {卡.蓝本.耗能}", 牌字, GUILayout.Height(28)))
            {
                出牌结果 结果 = 机.出牌(玩家, 下标);
                最近操作 = $"{名} 打出 {卡} → {结果}";
            }
        }

        if (临时.数量 > 0)
        {
            GUILayout.Space(4);
            GUILayout.Label("临时卡区（不占手牌上限，轮末消散）", 小字);
            for (int i = 0; i < 临时.数量; i++)
            {
                卡牌实例 卡 = 临时.取(i);
                int 下标 = i;
                if (GUILayout.Button($"[临时] {卡}", 牌字, GUILayout.Height(28)))
                {
                    出牌结果 结果 = 机.出牌临时(玩家, 下标);
                    最近操作 = $"{名} 打出临时卡 {卡} → {结果}";
                }
            }
        }

        GUILayout.Space(6);
        GUILayout.BeginHorizontal();

        if (GUILayout.Button($"{名} 确认", GUILayout.Height(32)))
        {
            // 先取版本再发命令，模拟"玩家看到那一刻的版本"。接网络时，客户端带的就是它自己看到的那个。
            int 版本 = 机.当前版本;
            确认结果 结果 = 机.提交确认(玩家, 版本);
            最近操作 = $"{名} 提交确认（看到版本 {版本}）→ {结果}";
        }

        if (GUILayout.Button($"{名} 取消", GUILayout.Height(32)))
        {
            int 版本 = 机.当前版本;
            确认结果 结果 = 机.取消确认(玩家, 版本);
            最近操作 = $"{名} 取消确认（看到版本 {版本}）→ {结果}";
        }

        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
    }

    private void 准备样式()
    {
        if (大字 != null) return;

        // IMGUI 的默认字体是 Arial，中文会显示成方块。直接要一个系统中文字体，别赌。
        Font 字体 = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "SimHei", "SimSun", "Arial" }, 18);

        大字 = new GUIStyle(GUI.skin.label) { fontSize = 18, font = 字体 };
        小字 = new GUIStyle(GUI.skin.label) { fontSize = 14, font = 字体 };
        小字.normal.textColor = new Color(0.82f, 0.82f, 0.68f);

        牌字 = new GUIStyle(GUI.skin.button) { fontSize = 15, font = 字体, alignment = TextAnchor.MiddleLeft };
    }
}
