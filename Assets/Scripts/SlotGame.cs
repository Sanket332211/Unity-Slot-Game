using System;

namespace Jackpot
{
    public enum Symbol { Seven, Cherries, Bell, Bar }

    public sealed class SlotGame
    {
        public const int InitialCredits = 40;
        public const int ReelCount = 3;
        public const int SymbolCount = 4;
        private static readonly int[] Awards = { 24, 6, 10, 16 };
        private readonly Func<int, int> next;
        private readonly Symbol[] stops = { Symbol.Cherries, Symbol.Seven, Symbol.Bell };

        public int Credits { get; private set; }
        public int FreeSpins { get; private set; }
        public int LastWin { get; private set; }
        public bool Spinning { get; private set; }
        public bool Empty { get { return Credits == 0 && FreeSpins == 0; } }

        public SlotGame(Func<int, int> randomIndex)
        {
            next = randomIndex;
            Credits = InitialCredits;
        }

        public Symbol Stop(int reel) { return stops[reel]; }
        public static int Award(Symbol symbol) { return Awards[(int)symbol]; }

        public bool Begin()
        {
            if (Spinning || Empty) return false;
            if (FreeSpins > 0) FreeSpins--;
            else Credits--;

            LastWin = 0;
            Spinning = true;
            // Draw once per reel. Animation timing never consumes gameplay randomness.
            for (int i = 0; i < ReelCount; i++)
                stops[i] = (Symbol)next(SymbolCount);
            return true;
        }

        public void Settle()
        {
            if (!Spinning) return;
            Spinning = false;
            if (stops[0] != stops[1] || stops[1] != stops[2]) return;

            LastWin = Award(stops[0]);
            Credits += LastWin;
            if (stops[0] == Symbol.Seven) FreeSpins += 2;
        }
    }
}
