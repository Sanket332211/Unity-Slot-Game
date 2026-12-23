using System;
using Jackpot;

class Rules
{
    static void Check(bool ok) { if (!ok) throw new Exception("Rule failed"); }

    static void Main()
    {
        int[] awards = { 24, 6, 10, 16 };
        int wins = 0;
        for (int n = 0; n < 64; n++)
        {
            int[] result = { n / 16, n / 4 % 4, n % 4 };
            int calls = 0;
            var game = new SlotGame(limit => { Check(limit == 4); return result[calls++]; });
            Check(game.Begin() && !game.Begin() && game.Credits == 39 && calls == 3);
            for (int i = 0; i < 3; i++)
            {
                var motion = new ReelMotion(i, (Symbol)((n + i) % 4));
                motion.RollTo(game.Stop(i));
                motion.Tick(0.6);
                Check(!motion.Stopped);
                motion.Tick(2.5);
                Check(motion.Stopped && motion.Position == result[i]);
            }
            game.Settle();
            game.Settle();
            int expected = n % 21 == 0 ? awards[n / 21] : 0;
            Check(game.LastWin == expected && game.Credits == 39 + expected);
            Check(game.FreeSpins == (n == 0 ? 2 : 0));
            if (game.LastWin > 0) wins++;
        }
        Check(wins == 4);
        int draw = 0;
        var session = new SlotGame(limit => draw++ < 3 ? 0 : draw % limit);
        for (int i = 0; i < 3; i++) { Check(session.Begin()); session.Settle(); }
        Check(session.FreeSpins == 0 && session.Credits == 63);
        for (int i = 0; i < 63; i++) { Check(session.Begin()); session.Settle(); }
        Check(session.Empty && !session.Begin());
        Console.WriteLine("PASS: 64 outcomes, 192 reel stops, settlement, bonus and exhaustion");
    }
}
