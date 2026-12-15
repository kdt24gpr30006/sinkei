using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MemoryMatch.Tests
{
    // T-24 (optional presentation): "+N" score pop-up on a match, tension text during the
    // 1s mismatch hold, and a "thinking..." marker while the CPU is deciding.
    // The board UI is built programmatically so the test never loads a scene mid-run.
    public class PresentationPlayTests
    {
        GameObject root;

        [UnityTest]
        public IEnumerator Match_PopsScoreAtMatchedPair_ThenFades()
        {
            var c = BuildHarness(); // Awake runs here and wires all UI helpers
            Start(c, GameMode.TwoPlayer);
            yield return null; // one Update/Refresh frame

            var g = GameOf(c);
            int a, b;
            FirstPair(g, out a, out b);
            Click(c, a);
            Click(c, b);
            yield return null;

            var pop = GameObject.Find("ScorePop");
            Assert.IsNotNull(pop, "ScorePop is created in Awake");
            var popText = pop.GetComponent<Text>();
            Assert.IsTrue(pop.activeSelf, "the pop-up shows right after a match");
            Assert.AreEqual("+100", popText.text, "first pair scores 10 remaining x 10");

            // Headless Unity runs thousands of frames per real second, so wait on
            // game time (the same clock the fade/timers use), not a frame count.
            float t0 = Time.time;
            while (pop.activeSelf && Time.time - t0 < 3f) yield return null;
            Assert.IsFalse(pop.activeSelf, "the pop-up fades out after ~1.2s of game time");
        }

        [UnityTest]
        public IEnumerator ChainMatch_PopsChainMultipliedPoints()
        {
            var c = BuildHarness();
            c.chainBonus = true;
            Start(c, GameMode.TwoPlayer);
            yield return null;

            var g = GameOf(c);
            int a, b;
            FirstPair(g, out a, out b);
            Click(c, a); Click(c, b);
            yield return null;

            int cc, dd;
            FirstPair(g, out cc, out dd);
            Click(c, cc); Click(c, dd);
            yield return null;

            var pop = GameObject.Find("ScorePop");
            Assert.IsNotNull(pop);
            var popText = pop.GetComponent<Text>();
            Assert.AreEqual("+180", popText.text, "second pair: 9 remaining x 10 x chain 2");
        }

        [UnityTest]
        public IEnumerator Mismatch_ShowsTensionText_ThenCpuThinking()
        {
            var c = BuildHarness();
            Start(c, GameMode.VsCpu);
            yield return null;

            var g = GameOf(c);
            int a, b;
            FirstMismatch(g, out a, out b);
            Click(c, a);
            Click(c, b);
            yield return null;

            var turnGo = GameObject.Find("TurnText");
            Assert.IsNotNull(turnGo, "TurnText exists");
            var turn = turnGo.GetComponent<Text>();
            Assert.IsTrue(c.pending, "the mismatched pair stays shown for a moment");
            Assert.IsTrue(turn.text.Contains("Not matched"), "HUD shows the tension text during the hold");

            float t0 = Time.time;
            while (c.pending && Time.time - t0 < 3f) yield return null; // real mismatchDelay is 1s
            Assert.IsFalse(c.pending, "the hold resolves after mismatchDelay");
            Assert.AreEqual(1, c.currentPlayer, "the turn passes to the CPU");
            Assert.IsTrue(turn.text.Contains("thinking"), "HUD marks the CPU's thinking pause");
        }

        [TearDown]
        public void Cleanup()
        {
            if (root != null) UnityEngine.Object.Destroy(root);
            root = null;
        }

        // Minimal stand-in for the MemoryMatch scene: same object names the controller looks for.
        MemoryGameController BuildHarness()
        {
            root = new GameObject("HarnessRoot");
            var board = new GameObject("Board");
            board.transform.parent = root.transform;

            for (int i = 0; i < MemoryGame.CardCount; i++)
            {
                var card = new GameObject("Card_" + i.ToString("00"), typeof(RectTransform));
                card.transform.parent = board.transform;
                card.AddComponent<Image>();
                card.AddComponent<Button>();
                var label = new GameObject("Label", typeof(RectTransform));
                label.transform.parent = card.transform;
                label.AddComponent<Text>();
            }

            foreach (var name in new[] { "ModeText", "TurnText", "P1Text", "P2Text", "ResultText" })
            {
                var t = new GameObject(name, typeof(RectTransform));
                t.transform.parent = root.transform;
                t.AddComponent<Text>();
            }

            var cursor = new GameObject("Cursor", typeof(RectTransform));
            cursor.transform.parent = root.transform;

            var titlePanel = new GameObject("TitlePanel");
            titlePanel.transform.parent = root.transform;
            foreach (var name in new[] { "Btn2P", "BtnCpu" })
            {
                var btn = new GameObject(name, typeof(RectTransform));
                btn.transform.parent = titlePanel.transform;
                btn.AddComponent<Image>();
                btn.AddComponent<Button>();
            }

            var restart = new GameObject("RestartButton");
            restart.transform.parent = root.transform;
            restart.AddComponent<Button>();
            var titleBtn = new GameObject("TitleButton");
            titleBtn.transform.parent = root.transform;
            titleBtn.AddComponent<Button>();

            var gameGo = new GameObject("Game");
            gameGo.transform.parent = root.transform;
            return gameGo.AddComponent<MemoryGameController>(); // Awake wires the UI here
        }

        static void Start(MemoryGameController c, GameMode mode)
        {
            c.seed = 1;
            var m = c.GetType().GetMethod("StartGame", BindingFlags.NonPublic | BindingFlags.Instance);
            if (m == null) throw new System.Exception("StartGame not found on controller");
            m.Invoke(c, new object[] { mode });
        }

        static void Click(MemoryGameController c, int index)
        {
            var m = c.GetType().GetMethod("OnCardClicked", BindingFlags.NonPublic | BindingFlags.Instance);
            if (m == null) throw new System.Exception("OnCardClicked not found on controller");
            m.Invoke(c, new object[] { index });
        }

        static MemoryGame GameOf(MemoryGameController c)
        {
            var f = c.GetType().GetField("game", BindingFlags.NonPublic | BindingFlags.Instance);
            if (f == null) throw new System.Exception("game field not found on controller");
            return (MemoryGame)f.GetValue(c);
        }

        static void FirstPair(MemoryGame g, out int a, out int b)
        {
            a = b = -1;
            for (int i = 0; i < MemoryGame.CardCount && b < 0; i++)
                if (!g.IsTaken(i))
                    for (int j = i + 1; j < MemoryGame.CardCount; j++)
                        if (!g.IsTaken(j) && g.SymbolAt(j) == g.SymbolAt(i)) { a = i; b = j; break; }
        }

        static void FirstMismatch(MemoryGame g, out int a, out int b)
        {
            a = b = -1;
            for (int i = 0; i < MemoryGame.CardCount && b < 0; i++)
                if (!g.IsTaken(i))
                    for (int j = i + 1; j < MemoryGame.CardCount; j++)
                        if (!g.IsTaken(j) && g.SymbolAt(j) != g.SymbolAt(i)) { a = i; b = j; break; }
        }
    }
}
