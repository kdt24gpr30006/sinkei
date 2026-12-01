namespace MemoryMatch
{
    // ギミックの設定(002)。既定はすべて無効 = 001 の挙動と同一。
    public class RuleSet
    {
        public const int MaxChainMultiplier = 3;
        public const double DefaultForgetChance = 0.2;
        public const int PenaltyPoints = 10;

        public bool ChainBonus { get; set; }
        public bool CpuDecay { get; set; }
        public bool SpecialPair { get; set; }
        public double ForgetChance { get; set; } = DefaultForgetChance;

        public static RuleSet Disabled { get { return new RuleSet(); } }
    }
}
