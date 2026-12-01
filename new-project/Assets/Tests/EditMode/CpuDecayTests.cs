using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // UT-11: FR-021 / AS-22〜AS-25
    public class CpuDecayTests
    {
        static RuleSet Rules()
        {
            var r = new RuleSet();
            r.CpuDecay = true;
            return r;
        }

        [Test]
        public void DefaultRule_HasNoDecay()
        {
            var d = RuleSet.Disabled;
            Assert.IsFalse(d.ChainBonus);
            Assert.IsFalse(d.CpuDecay);
            Assert.IsFalse(d.SpecialPair);
            Assert.AreEqual(0.2, RuleSet.DefaultForgetChance);
            Assert.AreEqual(RuleSet.DefaultForgetChance, Rules().ForgetChance);
        }

        [Test]
        public void ChanceOfOne_ClearsAllMemory()
        {
            var g = TestHelpers.NewGame(GameMode.VsCpu, 5, Rules());
            var brain = new CpuBrain(11, 1.0);
            for (int i = 0; i < MemoryGame.CardCount; i++) brain.Observe(i, g.SymbolAt(i));

            brain.Decay(1.0);
            for (int i = 0; i < MemoryGame.CardCount; i++) Assert.IsFalse(brain.Knows(i), "card " + i);
        }

        [Test]
        public void ChanceOfZero_KeepsAllMemory()
        {
            var g = TestHelpers.NewGame(GameMode.VsCpu, 5, Rules());
            var brain = new CpuBrain(11, 1.0);
            for (int i = 0; i < MemoryGame.CardCount; i++) brain.Observe(i, g.SymbolAt(i));

            brain.Decay(0.0);
            for (int i = 0; i < MemoryGame.CardCount; i++) Assert.IsTrue(brain.Knows(i), "card " + i);
        }

        [Test]
        public void DefaultChance_ForgetsAboutTwentyPercent()
        {
            int forgotten = 0, total = 0;
            for (int trial = 0; trial < 3000; trial++)
            {
                var g = TestHelpers.NewGame(GameMode.VsCpu, trial, Rules());
                var brain = new CpuBrain(trial, 1.0);
                for (int i = 0; i < MemoryGame.CardCount; i++) brain.Observe(i, g.SymbolAt(i));
                brain.Decay(RuleSet.DefaultForgetChance);
                for (int i = 0; i < MemoryGame.CardCount; i++)
                {
                    total++;
                    if (!brain.Knows(i)) forgotten++;
                }
            }
            double ratio = (double)forgotten / total;
            Assert.That(ratio, Is.EqualTo(RuleSet.DefaultForgetChance).Within(0.04), "ratio=" + ratio);
        }

        [Test]
        public void AfterDecay_TheCpuCannotPickFromMemoryItLost()
        {
            var g = TestHelpers.NewGame(GameMode.VsCpu, 3, Rules());
            var brain = new CpuBrain(17, 1.0);
            for (int i = 0; i < MemoryGame.CardCount; i++) brain.Observe(i, g.SymbolAt(i));

            // With every card remembered, the choice comes from memory (AS-08).
            int picked = brain.ChooseNext(g);
            Assert.IsTrue(brain.Knows(picked), "before decay the CPU picks a remembered card");

            // After forgetting everything it can only pick something it no longer remembers.
            brain.Decay(1.0);
            picked = brain.ChooseNext(g);
            Assert.IsFalse(g.IsTaken(picked));
            Assert.IsFalse(brain.Knows(picked), "it no longer remembers the card it picks");
        }

        [Test]
        public void WithoutDecay_TheBaseMemoryBehaviourIsUnchanged()
        {
            var g = TestHelpers.NewGame(GameMode.VsCpu, 3);
            var brain = new CpuBrain(17, 1.0);
            for (int i = 0; i < MemoryGame.CardCount; i++) brain.Observe(i, g.SymbolAt(i));
            int picked = brain.ChooseNext(g);
            Assert.IsTrue(brain.Knows(picked), "no decay call keeps AS-08 behaviour");
        }
    }
}
