namespace 海市.核心
{
    /// <summary>
    /// 卡牌稀有度。稀有度只决定空白卡基准 R，不决定"更强"——
    /// 策划案 6.3 的原话是"高稀有度提供更大的效果和机制空间，不保证自动优于低稀有度"。
    /// </summary>
    public enum 稀有度
    {
        F,
        E,
        D,
        C,
        B,
        A,
        S,
        SS,
        SSS,
    }

    public static class 稀有度基准
    {
        /// <summary>6.3 的基准表：F 8 ／ E 12 ／ D 16 ／ C 22 ／ B 28 ／ A 36 ／ S 46 ／ SS 58 ／ SSS 72。</summary>
        public static int 取(稀有度 稀有度)
        {
            switch (稀有度)
            {
                case 稀有度.F: return 8;
                case 稀有度.E: return 12;
                case 稀有度.D: return 16;
                case 稀有度.C: return 22;
                case 稀有度.B: return 28;
                case 稀有度.A: return 36;
                case 稀有度.S: return 46;
                case 稀有度.SS: return 58;
                case 稀有度.SSS: return 72;
                default: return 0;
            }
        }
    }
}
