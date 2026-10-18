#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using Echoes.Painterly.Level3;

namespace Echoes.Painterly.Editor.Tests
{
    [TestFixture]
    public class BubbleGameCoreTests
    {
        private BubbleGameCore _game;

        [SetUp]
        public void SetUp()
        {
            _game = new BubbleGameCore(evenCols: 8, oddCols: 7, maxRows: 14, dangerRow: 11, seed: 42);
            _game.ClearGrid();
        }

        [Test]
        public void HexGrid_Neighbors_CorrectForEvenAndOddRows()
        {
            // Row 0 is even (not offset). Check center (0, 3)
            List<GridPos> nEven = _game.GetNeighbors(0, 3);
            Assert.Contains(new GridPos(0, 2), nEven, "Left neighbor should exist");
            Assert.Contains(new GridPos(0, 4), nEven, "Right neighbor should exist");
            Assert.Contains(new GridPos(1, 2), nEven, "Bottom-left neighbor should be (1, 2)");
            Assert.Contains(new GridPos(1, 3), nEven, "Bottom-right neighbor should be (1, 3)");

            // Row 1 is odd (offset). Check center (1, 3)
            List<GridPos> nOdd = _game.GetNeighbors(1, 3);
            Assert.Contains(new GridPos(1, 2), nOdd, "Left neighbor should exist");
            Assert.Contains(new GridPos(1, 4), nOdd, "Right neighbor should exist");
            Assert.Contains(new GridPos(0, 3), nOdd, "Top-left neighbor should be (0, 3)");
            Assert.Contains(new GridPos(0, 4), nOdd, "Top-right neighbor should be (0, 4)");
            Assert.Contains(new GridPos(2, 3), nOdd, "Bottom-left neighbor should be (2, 3)");
            Assert.Contains(new GridPos(2, 4), nOdd, "Bottom-right neighbor should be (2, 4)");
        }

        [Test]
        public void Match3_MatchesAndPops_WhenThreeIdenticalColorsConnect()
        {
            _game.SetBubble(0, 1, BubbleColor.Blue);
            _game.SetBubble(0, 2, BubbleColor.Blue);

            bool placed = _game.TryPlaceBubble(0, 3, BubbleColor.Blue, out var matched, out var dropped);

            Assert.IsTrue(placed);
            Assert.AreEqual(3, matched.Count, "3 bubbles of the same color should match");
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(0, 1));
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(0, 2));
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(0, 3));
            Assert.AreEqual(3, _game.PoppedBubbleCount);
        }

        [Test]
        public void Match3_DoesNotPop_WhenFewerThanThreeColorsConnect()
        {
            _game.SetBubble(0, 1, BubbleColor.Blue);

            bool placed = _game.TryPlaceBubble(0, 2, BubbleColor.Blue, out var matched, out var dropped);

            Assert.IsTrue(placed);
            Assert.AreEqual(0, matched.Count, "2 bubbles should not pop");
            Assert.AreEqual(BubbleColor.Blue, _game.GetBubble(0, 1));
            Assert.AreEqual(BubbleColor.Blue, _game.GetBubble(0, 2));
            Assert.AreEqual(0, _game.PoppedBubbleCount);
        }

        [Test]
        public void OrphanDetection_DropsDisconnectedBubbles_WhenRootIsSevered()
        {
            // Setup ceiling root with Red bubbles
            _game.SetBubble(0, 0, BubbleColor.Red);
            _game.SetBubble(0, 1, BubbleColor.Red);
            // Suspended yellow bubble hanging from (0, 0)
            _game.SetBubble(1, 0, BubbleColor.Yellow);
            _game.SetBubble(2, 0, BubbleColor.Yellow);

            // Pop the root Red bubbles by matching a third at (0, 2)
            bool placed = _game.TryPlaceBubble(0, 2, BubbleColor.Red, out var matched, out var dropped);

            Assert.IsTrue(placed);
            Assert.AreEqual(3, matched.Count, "3 Red root bubbles should be popped");
            Assert.AreEqual(2, dropped.Count, "2 Yellow suspended bubbles should be dropped as orphans");
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(1, 0), "Suspended bubble should be cleared");
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(2, 0), "Suspended bubble should be cleared");
            Assert.AreEqual(5, _game.PoppedBubbleCount, "Total popped count should include dropped orphans");
        }

        [Test]
        public void RowPush_ShiftsRowsDown_AndInsertsNewRowAtCeiling()
        {
            _game.SetBubble(0, 2, BubbleColor.Green);
            _game.SetBubble(1, 2, BubbleColor.Purple);

            BubbleColor[] customRow = new BubbleColor[]
            {
                BubbleColor.Yellow, BubbleColor.Yellow, BubbleColor.Yellow
            };

            _game.PushRow(customRow);

            // Row 0 should now be new bubbles
            Assert.AreEqual(BubbleColor.Yellow, _game.GetBubble(0, 0));
            Assert.AreEqual(BubbleColor.Yellow, _game.GetBubble(0, 1));
            Assert.AreEqual(BubbleColor.Yellow, _game.GetBubble(0, 2));

            // Old row 0 should have shifted to row 1
            Assert.AreEqual(BubbleColor.Green, _game.GetBubble(1, 2));

            // Old row 1 should have shifted to row 2
            Assert.AreEqual(BubbleColor.Purple, _game.GetBubble(2, 2));
        }

        [Test]
        public void DangerLine_TriggersPenaltyAndClearsBottomRows_WhenBubblesReachDangerRow()
        {
            bool penaltyInvoked = false;
            _game.OnDangerPenalty += () => penaltyInvoked = true;

            // Place a bubble at danger row (row 11)
            _game.SetBubble(11, 2, BubbleColor.Red);
            _game.SetBubble(10, 2, BubbleColor.Blue);
            _game.SetBubble(9, 2, BubbleColor.Green);

            bool breached = _game.CheckDangerLine();

            Assert.IsTrue(breached, "Danger line should trigger breach");
            Assert.IsTrue(penaltyInvoked, "Danger penalty event should fire");
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(11, 2), "Bottom row 11 should be cleared");
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(10, 2), "Row 10 should be cleared");
            Assert.AreEqual(BubbleColor.None, _game.GetBubble(9, 2), "Row 9 should be cleared");
        }
    }
}
#endif
