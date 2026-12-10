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
        private readonly 确定性随机 随机源;
        private 卡牌蓝本[] 卡组;
        private int 已抽;

        /// <summary>
        /// 被"置于堆顶"的牌（【回笼】）。后放的先抽，也就是栈。
        ///
        /// 为什么不直接插进卡组数组：数组长度和 已抽 指针是一套账，
        /// 中间插一张就要把后面全部挪一格，抽牌顺序和重洗都会跟着乱。
        /// 顶牌独立一层，抽卡时先看它，语义最接近"堆顶"这两个字。
        /// </summary>
        private readonly List<卡牌蓝本> 顶牌 = new List<卡牌蓝本>();

        public 牌库(确定性随机 随机, int 张数)
        {
            if (张数 < 1) 张数 = 1;
            随机源 = 随机;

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
            随机源 = 随机;

            int 张数 = 卡组 == null || 卡组.Count == 0 ? 1 : 卡组.Count;
            this.卡组 = new 卡牌蓝本[张数];
            for (int i = 0; i < 张数; i++) this.卡组[i] = 卡组 == null || 卡组.Count == 0 ? null : 卡组[i];

            洗(this.卡组);
        }

        /// <summary>Fisher-Yates。构造函数与重洗共用同一段，保证两处不会写出两种洗法。</summary>
        private void 洗(卡牌蓝本[] 堆)
        {
            for (int i = 堆.Length - 1; i > 0; i--)
            {
                int 换到 = 随机源.取范围(i + 1);
                卡牌蓝本 暂存 = 堆[i];
                堆[i] = 堆[换到];
                堆[换到] = 暂存;
            }
        }

        /// <summary>
        /// 把弃牌堆洗回牌堆。用**同一个随机源**继续消耗，所以重洗也完全可复现。
        /// 不重洗的话，牌打完了就再也抽不到，手牌会单调耗尽，测不出任何中后期行为。
        /// </summary>
        public void 重洗(IReadOnlyList<卡牌蓝本> 弃牌)
        {
            if (卡组 == null || 弃牌 == null || 弃牌.Count == 0) return;

            卡组 = new 卡牌蓝本[弃牌.Count];
            for (int i = 0; i < 弃牌.Count; i++) 卡组[i] = 弃牌[i];

            洗(卡组);
            已抽 = 0;
        }

        public int 总张数 => 牌序 != null ? 牌序.Length : 卡组.Length;

        /// <summary>剩余可抽。卡组模式下抽空即为 0，等重洗。</summary>
        public int 剩余 => 总张数 - 已抽;

        /// <summary>编号模式专用：抽一张，返回牌号。抽空了从头复用，牌序本身不变。</summary>
        public int 抽()
        {
            if (牌序 == null) return 0; // 卡组模式下没有编号，别把 0 当成一张牌
            if (已抽 >= 牌序.Length) 已抽 = 0;
            return 牌序[已抽++];
        }

        /// <summary>
        /// 卡组模式专用：抽一张真卡。牌堆空了返回 null，由调用方决定要不要把弃牌堆洗回来。
        /// 这里不自己循环复用——"抽空"和"重洗"是两件事，混在一起会掩盖牌库真的空了。
        /// </summary>
        public 卡牌蓝本 抽卡()
        {
            if (顶牌.Count > 0)
            {
                卡牌蓝本 顶 = 顶牌[顶牌.Count - 1];
                顶牌.RemoveAt(顶牌.Count - 1);
                return 顶;
            }

            if (卡组 == null) return null;
            if (已抽 >= 卡组.Length) return null;
            return 卡组[已抽++];
        }

        /// <summary>
        /// 置于抽牌堆顶（【回笼】）。不耗随机源，所以它不影响同一颗种子下其余牌的抽取顺序。
        /// 重洗不清理顶牌：顶牌本来就不在弃牌堆里，洗的是已经打出去的牌。
        /// </summary>
        public void 置于堆顶(卡牌蓝本 卡)
        {
            if (卡 != null) 顶牌.Add(卡);
        }

        public int 顶牌数 => 顶牌.Count;

        /// <summary>当前是否有真卡可抽。状态机靠它决定走"抽到牌N"还是"抽卡入手"。</summary>
        public bool 有真卡 => 卡组 != null;
    }
}
