using System;
using System.Collections.Generic;

namespace 海市.核心
{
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
    /// 卡组核心资源的**持有量**：重水、庚金。
    ///
    /// 这里只回答"有多少、怎么变、留了什么账"，一条效果都不实现。
    /// 回血、护甲、暴击这些属于 资源效果，转化与支付属于它那边的调用方。
    /// 分家的理由：同一个"庚金"在不同卡组里效果完全不同，而"持有 3 点庚金"这件事对谁都一样。
    ///
    /// 没有选核心资源的卡组（新手预组）拿到的就是两个 0，不会因为字段存在而多出什么。
    /// </summary>
    public sealed class 资源池
    {
        private readonly HashSet<string> 已产出事件 = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<资源变化> 变化日志 = new List<资源变化>();

        public int 重水 { get; private set; }
        public int 庚金 { get; private set; }

        /// <summary>重水转化每轮一次（9.3）。由 进入新轮 复位，不在效果里复位。</summary>
        public bool 本轮已转化重水 { get; private set; }

        public IReadOnlyList<资源变化> 日志 => 变化日志.AsReadOnly();

        public 资源池(int 初始重水 = 0, int 初始庚金 = 0)
        {
            重水 = 初始重水;
            庚金 = 初始庚金;
        }

        public int 取(卡组资源 资源)
        {
            switch (资源)
            {
                case 卡组资源.重水: return 重水;
                case 卡组资源.庚金: return 庚金;
                default: return 0;
            }
        }

        /// <summary>只查不扣。跨资源的原子支付在 资源效果.尝试支付。</summary>
        public bool 够(卡组资源 资源, int 点数)
        {
            if (点数 < 0) return false;
            if (点数 == 0) return true;
            return 取(资源) >= 点数;
        }

        /// <summary>只扣一种资源。调用方必须先确保够，否则会扣出负数——这里直接挡住。</summary>
        internal bool 扣(卡组资源 资源, int 点数)
        {
            if (!够(资源, 点数)) return false;

            if (资源 == 卡组资源.重水) 重水 -= 点数;
            else if (资源 == 卡组资源.庚金) 庚金 -= 点数;
            else return false;

            return true;
        }

        /// <summary>轮初复位"本轮已转化重水"。轮初是每轮唯一的复位点。</summary>
        public void 进入新轮() => 本轮已转化重水 = false;

        internal void 标记已转化重水() => 本轮已转化重水 = true;

        /// <summary>
        /// 资源产出（9.5 第 1 条）：同一个事件 ID 只产出一次，记下变化前后值。
        /// 查重与登记是同一步（HashSet.Add），中间没有可插入的窗口。
        /// </summary>
        public bool 产出(卡组资源 资源, int 点数, string 事件ID, string 来源)
        {
            if (点数 <= 0) return false;
            if (资源 != 卡组资源.重水 && 资源 != 卡组资源.庚金) return false;
            if (string.IsNullOrEmpty(事件ID)) return false;
            if (!已产出事件.Add(事件ID)) return false;

            int 前 = 取(资源);
            if (资源 == 卡组资源.重水) 重水 += 点数;
            else 庚金 += 点数;

            变化日志.Add(new 资源变化(事件ID, 资源, 前, 前 + 点数, 来源));
            return true;
        }

        /// <summary>消耗也要留痕：9.5 第 5 条要求日志里能查到消耗来源与前后值。</summary>
        public void 记消耗(string 事件ID, 卡组资源 资源, int 变化前, int 变化后, string 来源)
            => 变化日志.Add(new 资源变化(事件ID, 资源, 变化前, 变化后, 来源));
    }
}
