namespace 海市.核心
{
    /// <summary>
    /// 可复现的伪随机。只用整数运算，不用 UnityEngine.Random，也不用 System.Random。
    ///
    /// 理由很直接：这两者的算法都不承诺跨版本、跨平台稳定。第 4 周的判据是
    /// "重放 1000 次逐字节一致"，一次引擎升级就让抽牌顺序变了，等于地基里埋了颗雷。
    /// 自己实现十行，换来的是"结果只由种子决定"这件事可以写在注释里当契约。
    ///
    /// 算法是 SplitMix64：状态自增 + 两轮乘法混淆。统计性质够抽牌用，且全是定长整数运算，
    /// 任何平台、任何 C# 运行时算出来的位模式都一样。
    /// </summary>
    public sealed class 确定性随机
    {
        private const ulong 黄金比例 = 0x9E3779B97F4A7C15UL;

        private ulong 状态;

        public 确定性随机(ulong 种子)
        {
            状态 = 种子;
        }

        public ulong 取64位()
        {
            unchecked
            {
                状态 += 黄金比例;

                ulong 值 = 状态;
                值 = (值 ^ (值 >> 30)) * 0xBF58476D1CE4E5B9UL;
                值 = (值 ^ (值 >> 27)) * 0x94D049BB133111EBUL;
                return 值 ^ (值 >> 31);
            }
        }

        /// <summary>
        /// 返回 [0, 上限) 的整数。用取模，存在极小的分布偏向；
        /// 抽牌这种量级（几十张牌、几十次抽取）可以忽略，不值得为此上拒绝采样。
        /// </summary>
        public int 取范围(int 上限)
        {
            if (上限 <= 0) return 0;
            return (int)(取64位() % (ulong)上限);
        }
    }
}
