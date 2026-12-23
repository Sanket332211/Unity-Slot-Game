using System;

namespace Jackpot
{
    public sealed class ReelMotion
    {
        private readonly double duration;
        private readonly int index;
        private int start, travel;
        public double Position { get; private set; }
        public bool Stopped { get; private set; }

        public ReelMotion(int reel, Symbol initial)
        {
            index = reel;
            duration = 1.25 + reel * 0.32;
            Position = (int)initial;
            Stopped = true;
        }

        public void RollTo(Symbol target)
        {
            start = (int)Position;
            int count = SlotGame.SymbolCount;
            travel = (3 + index) * count + ((int)target - start + count) % count;
            Stopped = false;
        }

        public void Tick(double elapsed)
        {
            if (Stopped) return;
            if (elapsed >= duration)
            {
                // Snap to an integer and discard completed turns to avoid drift.
                Position = (start + travel) % SlotGame.SymbolCount;
                Stopped = true;
                return;
            }
            double t = Math.Max(0, elapsed / duration);
            Position = start + travel * (t * t * (3 - 2 * t));
        }
    }
}
