using System;
using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>重水的两种转化去向（9.3）：回复 4 点生命，或获得 4 点护甲，由玩家选。</summary>
    public enum 重水用途
    {
        回复生命,
        获得护甲,
    }

    /// <summary>一次资源变化。9.5 要求日志记下"变化前后值 + 来源 + 事件 ID"，回放与断线恢复共用同一份。</summary>
    public readonly struct 资源变化
    {
        /// <summary>去重用的唯一键。同一事件 ID 不会产出第二条（9.5 第 1 条）。</summary>
        public string 事件ID { get; }

        public 卡组资源 资源 { get; }
        public int 变化前 { get; }
        public int 变化后 { get; }
        public string 来源 { get; }

        public int 差值 => 变化后 - 变化前;

        public 资源变化(string 事件ID, 卡组资源 资源, int 变化前, int 变化后, string 来源)
        {
            this.事件ID = 事件ID;
            this.资源 = 资源;
            this.变化前 = 变化前;
            this.变化后 = 变化后;
            this.来源 = 来源;
        }

        public override string ToString()
            => $"{资源} {变化前}→{变化后}（{差值:+#;-#;0}）｜{来源}｜{事件ID}";
    }

    /// <summary>
    /// 一方的战斗数值：生命、护甲、能量、重水、庚金。
    ///
    /// 策划案 5.1 只给了能量的初值与循环：初始 4、上限 10、每个轮初恢复 3、不按现实时间恢复。
    /// 9.3 / 9.5 给了两种核心资源的规则，这里落成同一个对象，理由是它们共享同一条支付路径——
    /// 9.5 第 2 条要求"资源消耗与能量在同一支付阶段原子扣除，任一不足则全部不扣"。
    /// 分成两个对象就再也保证不了"原子"。
    ///
    /// 生命初值策划案没写死，构造时给参数；P0 只要求能算，不要求平衡。
    /// </summary>
    public sealed class 战斗数值
    {
        // 5.1 表里的设计初值
        public const int 初始能量 = 4;
        public const int 能量上限 = 10;
        public const int 轮初回能量 = 3;

        // 9.3 重水
        public const int 重水转化消耗 = 2;
        public const int 重水转化收益 = 4;

        // 9.3 庚金
        public const int 庚金暴击上限 = 10;

        private readonly HashSet<string> 已产出事件 = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<资源变化> 变化日志 = new List<资源变化>();

        public int 生命上限 { get; }
        public int 生命 { get; private set; }
        public int 护甲 { get; private set; }
        public int 能量 { get; private set; }

        public int 重水 { get; private set; }
        public int 庚金 { get; private set; }

        /// <summary>重水转化每轮一次（9.3）。轮初由状态机调用 进入新轮 清掉。</summary>
        public bool 本轮已转化重水 { get; private set; }

        public bool 已死亡 => 生命 <= 0;

        public IReadOnlyList<资源变化> 资源日志 => 变化日志.AsReadOnly();

        public 战斗数值(int 生命上限 = 20, int 初始重水 = 0, int 初始庚金 = 0)
        {
            this.生命上限 = 生命上限;
            生命 = 生命上限;
            能量 = 初始能量;
            重水 = 初始重水;
            庚金 = 初始庚金;
        }

        /// <summary>庚金的暴击加成：每持有 1 点 +1 个百分点，封顶 +10（9.3）。</summary>
        public int 暴击百分点 => Math.Min(庚金, 庚金暴击上限);

        /// <summary>
        /// 轮初回能。5.1：每个轮初恢复 3，上限 10；不按现实时间恢复，所以等待不产能量。
        /// 返回实际回了多少（满了就是 0），方便断言与面板显示。
        /// </summary>
        public int 轮初回能()
        {
            int 回 = Math.Min(轮初回能量, 能量上限 - 能量);
            if (回 < 0) 回 = 0;
            能量 += 回;
            本轮已转化重水 = false; // 每轮一次的限制在轮初重置
            return 回;
        }

        /// <summary>
        /// 同一次支付里扣能量和资源（9.5 第 2 条）。
        /// **原子**：任何一项不足，则一项都不扣——不能出现"能量扣了、资源不够所以卡没打出去"的半状态。
        /// 这里不做"付不出就报错"的异常，返回 false 让调用方决定是拒绝指令还是回滚。
        /// </summary>
        public bool 尝试支付(int 耗能, 卡组资源 资源, int 资源点数)
        {
            if (耗能 < 0 || 资源点数 < 0) return false;
            if (能量 < 耗能) return false;

            if (资源点数 > 0)
            {
                if (资源 == 卡组资源.重水 && 重水 < 资源点数) return false;
                if (资源 == 卡组资源.庚金 && 庚金 < 资源点数) return false;
                if (资源 == 卡组资源.无) return false; // 没有资源却要扣资源，只有调用方算错这一种可能
            }

            能量 -= 耗能;
            if (资源点数 > 0)
            {
                if (资源 == 卡组资源.重水) 重水 -= 资源点数;
                if (资源 == 卡组资源.庚金) 庚金 -= 资源点数;
            }
            return true;
        }

        /// <summary>
        /// 重水主动转化（9.3 / 9.5 第 4 条）：行动阶段、每轮一次、耗 2 点，回复 4 生命或获得 4 护甲。
        /// 已确认结束、已死亡、终局时不能用——这三条是 9.5 点名的边界，用阶段参数一次性卡住。
        /// </summary>
        public bool 转化重水(重水用途 用途, 回合阶段 阶段, bool 已确认结束 = false)
        {
            if (阶段 != 回合阶段.双方行动 && 阶段 != 回合阶段.单方就绪) return false;
            if (已确认结束) return false;   // 确认结束后不能再用
            if (已死亡) return false;
            if (本轮已转化重水) return false;
            if (重水 < 重水转化消耗) return false;

            重水 -= 重水转化消耗;
            本轮已转化重水 = true;

            if (用途 == 重水用途.回复生命)
                生命 = Math.Min(生命上限, 生命 + 重水转化收益);
            else
                护甲 += 重水转化收益;

            return true;
        }

        /// <summary>
        /// 资源产出（9.5 第 1 条）：主效果阶段创建唯一的"资源变化"事件，记前后值；
        /// 同一事件 ID 只产出一次——重放或重连时重复投递同一个 ID，不能凭空多出资源。
        /// </summary>
        public bool 产出资源(卡组资源 资源, int 点数, string 事件ID, string 来源)
        {
            if (点数 <= 0) return false;
            if (资源 != 卡组资源.重水 && 资源 != 卡组资源.庚金) return false;
            if (!已产出事件.Add(事件ID)) return false; // 一步完成"查重 + 登记"

            int 前 = 资源 == 卡组资源.重水 ? 重水 : 庚金;
            if (资源 == 卡组资源.重水) 重水 += 点数;
            else 庚金 += 点数;

            变化日志.Add(new 资源变化(事件ID, 资源, 前, 前 + 点数, 来源));
            return true;
        }

        /// <summary>支付也要留痕：9.5 第 5 条要求日志里能查到消耗来源与前后值。</summary>
        public void 记支付(string 事件ID, 卡组资源 资源, int 变化前, int 变化后, string 来源)
            => 变化日志.Add(new 资源变化(事件ID, 资源, 变化前, 变化后, 来源));
    }
}
