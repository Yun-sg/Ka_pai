using System;

namespace 海市.核心
{
    /// <summary>
    /// 一次效果执行的唯一身份：(触发时机, 轮次号, 来源实体, 效果序号)。
    ///
    /// 为什么不用 bool 记"本轮已触发"：bool 只有一位信息，它分不清"哪一轮、哪个来源、第几个效果"。
    /// 一旦同一轮里有第二个来源触发了同名效果（比如词条也让"抽牌"执行一次），
    /// bool 会把第二次一起吞掉，而且事后完全无法从日志里看出吞了什么。
    /// 键是四元组，任何一个字段不同就是另一件事，去重和追查都只靠这一个结构。
    ///
    /// 值语义：字段全等即相等，可以直接放进 HashSet、当 Dictionary 的键。
    /// </summary>
    public readonly struct 幂等键 : IEquatable<幂等键>
    {
        public 触发时机 时机 { get; }
        public int 轮次号 { get; }
        public string 来源实体 { get; }
        public int 效果序号 { get; }

        public 幂等键(触发时机 时机, int 轮次号, string 来源实体, int 效果序号)
        {
            // 必须写 this.，否则左边会被解析成参数自己，变成"赋值给自己"
            this.时机 = 时机;
            this.轮次号 = 轮次号;
            this.来源实体 = 来源实体;
            this.效果序号 = 效果序号;
        }

        public bool Equals(幂等键 其他)
            => 时机 == 其他.时机
            && 轮次号 == 其他.轮次号
            && 效果序号 == 其他.效果序号
            // 序号比对用 Ordinal：实体名是标识符不是给人读的文本，
            // 用当前区域设置比较会让某些语言的排序规则影响相等判定，重放时可能在不同机器上分叉。
            && string.Equals(来源实体, 其他.来源实体, StringComparison.Ordinal);

        public override bool Equals(object 对象) => 对象 is 幂等键 其他 && Equals(其他);

        public override int GetHashCode()
        {
            unchecked
            {
                int 哈希 = (int)时机;
                哈希 = 哈希 * 397 ^ 轮次号;
                哈希 = 哈希 * 397 ^ 效果序号;
                哈希 = 哈希 * 397 ^ (来源实体 == null ? 0 : 来源实体.GetHashCode());
                return 哈希;
            }
        }

        public static bool operator ==(幂等键 左, 幂等键 右) => 左.Equals(右);
        public static bool operator !=(幂等键 左, 幂等键 右) => !左.Equals(右);

        public override string ToString() => $"{时机}#第{轮次号}轮#{来源实体}#效果{效果序号}";
    }
}
