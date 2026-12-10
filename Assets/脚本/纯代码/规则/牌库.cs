namespace 海市.核心
{
    /// <summary>
    /// 一副可复现的牌堆。构造时用给定的随机源做一次 Fisher-Yates 洗牌，
    /// 之后每次 抽 都只是按顺序取——所以同一颗种子永远抽出同一串牌。
    ///
    /// 第 4 周这里还是占位：牌只有编号，没有花色、费用、效果。
    /// 它的唯一职责是让"随机性"这个变量进得来，好让 G1 的第二条判据（换种子结果必须不同）成立。
    /// </summary>
    public sealed class 牌库
    {
        private readonly int[] 牌序;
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

        public int 总张数 => 牌序.Length;

        public int 剩余 => 牌序.Length - 已抽;

        /// <summary>
        /// 抽一张，返回牌号。抽空了从头复用：牌序本身不变，所以仍然可复现。
        /// 真卡组会有弃牌堆，那是第 9 周资源系统的事，这里刻意保持最笨的版本。
        /// </summary>
        public int 抽()
        {
            if (已抽 >= 牌序.Length) 已抽 = 0;
            return 牌序[已抽++];
        }
    }
}
