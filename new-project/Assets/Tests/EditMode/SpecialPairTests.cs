using NUnit.Framework;

namespace MemoryMatch.Tests
{
    // UT-12: FR-020 / AS-26〜AS-29
    public class SpecialPairTests
    {
        static RuleSet Rules()
        {
            var r = new RuleSet();
            r.SpecialPair = true;
            return r;
        }

        static int[] PairOfSymbol(MemoryGame g, int symbol)
        {
            int a = -1, b = -1;
            for (int i = 0; i < MemoryGame.CardCount; i++)
            {
                if (g.SymbolAt(i) != symbol) continue;
                if (a < 0) a = i; else b = i;
            }
            return new int[] { a, b };
        }

        static int AnyOtherCard(MemoryGame g, int symbol)
        {
            for (int i = 0; i < MemoryGame.CardCount; i++)
                if (g.SymbolAt(i) != symbol) return i;
            return -1;
        }

        [Test]
        public void ExactlyOnePair_IsSpecial_AndDeterministicFromSeed()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 7, Rules());
            int sym = g.SpecialSymbol;
            Assert.That(sym, Is.InRange(0, MemoryGame.PairCount - 1));

            int count = 0;
            for (int i = 0; i < MemoryGame.CardCount; i++) if (g.IsSpecial(i)) count++;
            Assert.AreEqual(2, count, "exactly two cards (one pair) are special");

            var same = TestHelpers.NewGame(GameMode.TwoPlayer, 7, Rules());
            Assert.AreEqual(sym, same.SpecialSymbol, "same seed gives the same special pair");
        }

        [Test]
        public void Disabled_HasNoSpecialPair()
        {
            var g = TestHelpers.NewGame();
            Assert.AreEqual(-1, g.SpecialSymbol);
            for (int i = 0; i < MemoryGame.CardCount; i++) Assert.IsFalse(g.IsSpecial(i));
        }

        [Test]
        public void SpecialPair_ScoresDouble()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 7, Rules());
            int[] pair = PairOfSymbol(g, g.SpecialSymbol);
            g.TryFlip(pair[0]);
            g.TryFlip(pair[1]);
            Assert.AreEqual(MemoryGame.PairCount * 10 * 2, g.Score(0), "first pair taken is base x10 times special x2");
            Assert.AreEqual(1, g.Pairs(0));
        }

        [Test]
        public void MismatchInvolvingASpecialCard_GivesOpponentThePenalty()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 7, Rules());
            int[] pair = PairOfSymbol(g, g.SpecialSymbol);
            int other = AnyOtherCard(g, g.SpecialSymbol);

            g.TryFlip(pair[0]);
            g.TryFlip(other);

            Assert.IsTrue(g.IsPending);
            Assert.AreEqual(0, g.Score(0));
            Assert.AreEqual(RuleSet.PenaltyPoints, g.Score(1), "penalty is applied at the moment of judgement");

            g.ResolvePending();
            Assert.AreEqual(RuleSet.PenaltyPoints, g.Score(1), "resolve does not change the score again");
        }

        [Test]
        public void MismatchWithoutASpecialCard_KeepsScoresUnchanged()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 7, Rules());
            int sym = g.SpecialSymbol;
            int a = -1, b = -1;
            for (int i = 0; i < MemoryGame.CardCount && a < 0; i++)
                if (g.SymbolAt(i) != sym) a = i;
            for (int i = 0; i < MemoryGame.CardCount; i++)
                if (g.SymbolAt(i) != g.SymbolAt(a) && g.SymbolAt(i) != sym) { b = i; break; }

            g.TryFlip(a);
            g.TryFlip(b);
            Assert.IsTrue(g.IsPending);
            Assert.AreEqual(0, g.Score(0));
            Assert.AreEqual(0, g.Score(1));
        }

        [Test]
        public void ChainAndSpecial_DoNotMultiply_TheHigherMultiplierWins()
        {
            var g = TestHelpers.NewGame(GameMode.TwoPlayer, 7, Rules());
            int sym = g.SpecialSymbol;

            // First pair of the turn: a normal pair (multiplier 1).
            int a = -1, b = -1;
            for (int i = 0; i < MemoryGame.CardCount && a < 0; i++)
                if (g.SymbolAt(i) != sym) a = i;
            for (int i = 0; i < MemoryGame.CardCount; i++)
                if (i != a && g.SymbolAt(i) == g.SymbolAt(a)) { b = i; break; }
            g.TryFlip(a); g.TryFlip(b);
            Assert.AreEqual(MemoryGame.PairCount * 10, g.Score(0));

            // Second consecutive pair: the special one. max(2, 2), not 2*2.
            int[] sp = PairOfSymbol(g, sym);
            g.TryFlip(sp[0]); g.TryFlip(sp[1]);
            Assert.AreEqual(MemoryGame.PairCount * 10 + (MemoryGame.PairCount - 1) * 10 * 2, g.Score(0));
        }
    }
}
