namespace 海市.核心
{
    /// <summary>
    /// FNV-1a 64 位。只做一件事，两处共用：战斗结果的指纹、规则图的指纹。
    /// 刻意不用 SHA256——只为一个比对值引入加密库不划算，而 FNV 的字节级定义简单到可以背下来，
    /// 跨平台、跨 .NET 版本都不会变（这正是第 4 周 G1 要求的东西）。
    /// </summary>
    public static class 哈希
    {
        private const ulong 偏移基数 = 14695981039346656037UL;
        private const ulong 质数 = 1099511628211UL;

        public static ulong Fnv1a64(byte[] 数据)
        {
            unchecked
            {
                ulong 结果 = 偏移基数;
                for (int i = 0; i < 数据.Length; i++)
                {
                    结果 ^= 数据[i];
                    结果 *= 质数;
                }
                return 结果;
            }
        }
    }
}
