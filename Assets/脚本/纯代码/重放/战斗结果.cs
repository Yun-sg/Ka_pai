using System.Collections.Generic;
using System.Text;

namespace 海市.核心
{
    /// <summary>
    /// 一次重放跑出来的东西。判据是"逐字节一致"，所以这里除了给人看的事件文本，
    /// 还直接存了一份 UTF-8 字节——比字符串相等比较更接近 G1 的原话，
    /// 也顺手挡住了"看起来一样但其实有不可见字符差异"这类假通过。
    /// </summary>
    public sealed class 战斗结果
    {
        /// <summary>按发生顺序排列的事件文本。人看这个。</summary>
        public IReadOnlyList<string> 事件 { get; }

        public int 轮次 { get; }

        public 回合阶段 阶段 { get; }

        /// <summary>事件用换行拼起来的规范文本。指纹就是从它算出来的。</summary>
        public string 规范串 { get; }

        /// <summary>规范串的 UTF-8 字节。逐字节比较比的就是它。</summary>
        public byte[] 字节 { get; }

        /// <summary>
        /// FNV-1a 64 位指纹。刻意不用 SHA256：只为一个比对值引入加密库不划算，
        /// 而 FNV 的字节级定义简单到可以背下来，跨平台、跨版本都不会变。
        /// </summary>
        public ulong 指纹 { get; }

        public 战斗结果(IReadOnlyList<string> 事件, int 轮次, 回合阶段 阶段)
        {
            var 副本 = new List<string>(事件.Count);
            for (int i = 0; i < 事件.Count; i++) 副本.Add(事件[i]);

            this.事件 = 副本.AsReadOnly();
            this.轮次 = 轮次;
            this.阶段 = 阶段;

            规范串 = string.Join("\n", 副本);
            字节 = Encoding.UTF8.GetBytes(规范串);
            指纹 = 算指纹(字节);
        }

        public bool 逐字节相同(战斗结果 其他)
        {
            if (其他 == null || 字节.Length != 其他.字节.Length) return false;

            for (int i = 0; i < 字节.Length; i++)
                if (字节[i] != 其他.字节[i]) return false;

            return true;
        }

        public static ulong 算指纹(byte[] 数据)
        {
            unchecked
            {
                ulong 哈希 = 14695981039346656037UL; // FNV 偏移基数
                for (int i = 0; i < 数据.Length; i++)
                {
                    哈希 ^= 数据[i];
                    哈希 *= 1099511628211UL;         // FNV 质数
                }
                return 哈希;
            }
        }

        public override string ToString() => $"第{轮次}轮 {阶段} 指纹={指纹:X16} 事件{事件.Count}条";
    }
}
