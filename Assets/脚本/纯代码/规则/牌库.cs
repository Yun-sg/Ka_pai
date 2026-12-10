using System.Collections.Generic;

namespace 海市.核心
{
    /// <summary>
    /// 一副可复现的牌堆。构造时用给定的随机源做一次 Fisher-Yates 洗牌，
    /// 之后每次抽都只是按顺序取——所以同一颗种子永远抽出同一串牌。
    ///
    /// 有两种模式：
    /// 1. **编号模式**（张数）：这是第 4 周的占位，只吐序号。它的唯一职责是让随机性进得来，
    ///    好让 G1 的第二条判据（换种子结果必须不同）成立。默认战斗仍走这一条。
    /// 2. **卡组模式**（蓝本列表）：真卡。抽出来的是 卡牌蓝本，能被手牌接住、被出牌打出去。
    ///
    /// 抽空后从头复用。真卡组会有弃牌堆，那要等轮末清理落地（5.3）再换。
    /// </summary>
    public sealed class 牌库
    {
        private readonly int[] 牌序;
        private readonly 卡牌蓝本[] 卡组;
        private int 已抽;

        public 牌库(确定性随机 随机, int 张数)
        {
            if (张数 < 1) 张数 = 1;

            牌序 = new int[张数];
            for (int i = 0; i < 张数; i++) 牌序[i] = i + 1;

            // Fisher-Yates：从后往前，第 i 张和 [0, i] 中随机一张交换。
            // 每张牌只参与一次交换，所以每种排列等概率，且结果只取决于随机源。
            for (int i = 张数 - 1; i > 0; i--)
            {
                int 换到 = 随机.取范围(i + 1);
                int 暂存 = 牌序[i];
                牌序[i] = 牌序[换到];
                牌序[换到] = 暂存;
            }
        }

        public 牌库(确定性随机 随机, IReadOnlyList<卡牌蓝本> 卡组)
        {
            int 张数 = 卡组 == null || 卡组.Count == 0 ? 1 : 卡组.Count;
            this.卡组 = new 卡牌蓝本[张数];
            for (int i = 0; i < 张数; i++) this.卡组[i] = 卡组 == null || 卡组.Count == 0 ? null : 卡组[i];

            for (int i = 张数 - 1; i > 0; i--)
            {
                int 换到 = 随机.取范围(i + 1);
                卡牌蓝本 暂存 = this.卡组[i];
                this.卡组[i] = this.卡组[换到];
                this.卡组[换到] = 暂存;
            }
        }

        public int 总张数 => 牌序 != null ? 牌序.Length : 卡组.Length;

        public int 剩余 => 总张数 - 已抽;

        /// <summary>编号模式专用：抽一张，返回牌号。抽空了从头复用，牌序本身不变。</summary>
        public int 抽()
        {
            if (牌序 == null) return 0; // 卡组模式下没有编号，别把 0 当成一张牌
            if (已抽 >= 牌序.Length) 已抽 = 0;
            return 牌序[已抽++];
        }

        /// <summary>卡组模式专用：抽一张真卡。抽空了从头复用。</summary>
        public 卡牌蓝本 抽卡()
        {
            if (卡组 == null) return null;
            if (已抽 >= 卡组.Length) 已抽 = 0;
            return 卡组[已抽++];
        }

        /// <summary>当前是否有真卡可抽。状态机靠它决定走"抽到牌N"还是"抽卡入手"。</summary>
        public bool 有真卡 => 卡组 != null;
    }
}
