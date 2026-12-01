using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // UT-10: FR-017, FR-019 / AS-18〜AS-21
    public class ChainTests
    {
        static RuleSet Rules()
        {
            var r = new RuleSet();
            r.ChainBonus = true;
            return r;
        }

        [Test]
        public void SecondAndThirdConsecutivePair_ScoresDoubleThenTriple()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 1, Rules());
            int a, b;
            TestHelpers.FindPair(g, 0, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            Assert.AreEqual(100, g.Score(0), "first pair in a turn is x1");
            Assert.AreEqual(1, g.ChainMultiplier);

            TestHelpers.FindPair(g, 1, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            Assert.AreEqual(100 + 90 * 2, g.Score(0), "second consecutive pair is x2");
            Assert.AreEqual(2, g.ChainMultiplier);

            TestHelpers.FindPair(g, 2, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            Assert.AreEqual(100 + 180 + 80 * 3, g.Score(0), "third consecutive pair is x3");
            Assert.AreEqual(3, g.ChainMultiplier);
        }

        [Test]
        public void ChainMultiplier_IsCappedAtThree()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 1, Rules());
            int expected = 0;
            for (int p = 0; p < MemoryGame.PairCount; p++)
            {
                int a, b;
                TestHelpers.FindPair(g, p, out a, out b);
                g.TryFlip(a); g.TryFlip(b);
                int mult = p == 0 ? 1 : (p < 3 ? p + 1 : RuleSet.MaxChainMultiplier);
                expected += (MemoryGame.PairCount - p) * 10 * mult;
                Assert.AreEqual(expected, g.Score(0), "after pair " + p);
            }
            Assert.AreEqual(3, g.ChainMultiplier);
            Assert.AreNotEqual(550, g.Score(0), "chain changes the fixed total of 550");
        }

        [Test]
        public void Chain_ResetsWhenTheTurnChangesAfterAMismatch()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 1, Rules());
            int a, b;
            TestHelpers.FindPair(g, 0, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            Assert.AreEqual(100, g.Score(0));

            TestHelpers.FindMismatch(g, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            Assert.IsTrue(g.IsPending);

            g.ResolvePending();
            Assert.AreEqual(1, g.CurrentPlayer);
            Assert.AreEqual(0, g.ChainMultiplier, "chain does not carry across turns");

            TestHelpers.FindPair(g, 1, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            Assert.AreEqual(90, g.Score(1), "first pair of the new turn is x1");
        }

        [Test]
        public void StartAndRestart_ResetTheChain()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 1, Rules());
            int a, b;
            TestHelpers.FindPair(g, 0, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            TestHelpers.FindPair(g, 1, out a, out b);
            g.TryFlip(a); g.TryFlip(b);
            Assert.AreEqual(2, g.ChainMultiplier);

            g.Restart();
            Assert.AreEqual(0, g.ChainMultiplier);
            Assert.AreEqual(0, g.Score(0));

            g.Start(GameMode.TwoPlayer, 1, Rules());
            Assert.AreEqual(0, g.ChainMultiplier);
        }

        [Test]
        public void Disabled_RulesKeepTheBaseScores()
        {
            var g = TestHelpers.NewGame();
            Assert.IsFalse(g.Rules.ChainBonus);
            int expected = 0;
            for (int p = 0; p < MemoryGame.PairCount; p++)
            {
                int a, b;
                TestHelpers.FindPair(g, p, out a, out b);
                g.TryFlip(a); g.TryFlip(b);
                expected += (MemoryGame.PairCount - p) * 10;
                Assert.AreEqual(expected, g.Score(0), "after pair " + p);
            }
            Assert.AreEqual(550, g.Score(0));
        }
    }
}
