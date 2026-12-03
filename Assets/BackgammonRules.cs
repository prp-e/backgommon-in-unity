using System.Collections.Generic;

public sealed class BackgammonRules
{
    public const int Bar = 24;
    public const int Off = 25;
    public readonly int[] Points = new int[24];
    public readonly int[] OnBar = new int[2];
    public readonly int[] BorneOff = new int[2];

    public readonly struct Move
    {
        public readonly int From, To, Die;

        public Move(int from, int to, int die)
        {
            From = from;
            To = to;
            Die = die;
        }
    }

    public BackgammonRules()
    {
        Points[23] = 2;
        Points[12] = 5;
        Points[7] = 3;
        Points[5] = 5;
        for (int i = 12; i < 24; i++)
            Points[23 - i] -= Points[i];
        Points[16] = -3;
        Points[18] = -5;
    }

    BackgammonRules(BackgammonRules other)
    {
        other.Points.CopyTo(Points, 0);
        other.OnBar.CopyTo(OnBar, 0);
        other.BorneOff.CopyTo(BorneOff, 0);
    }

    public static int OpeningWinner(int first, int second) => first == second ? -1 : first < second ? 0 : 1;

    public static int Sign(int player) => player == 0 ? 1 : -1;
    public static int Point(int player, int relative) => player == 0 ? relative : 23 - relative;

    IEnumerable<Move> Steps(int player, int die)
    {
        int sign = Sign(player);
        if (OnBar[player] > 0)
        {
            int target = Point(player, 24 - die);
            if (Points[target] * sign >= -1)
                yield return new Move(Bar, target, die);
            yield break;
        }

        int highest = -1;
        for (int relative = 23; relative >= 0; relative--)
        {
            int source = Point(player, relative);
            if (Points[source] * sign <= 0)
                continue;
            if (highest < 0)
                highest = relative;
            int destination = relative - die;
            if (destination >= 0)
            {
                int target = Point(player, destination);
                if (Points[target] * sign >= -1)
                    yield return new Move(source, target, die);
            }
            else if (highest < 6 && (destination == -1 || relative == highest))
                yield return new Move(source, Off, die);
        }
    }

    public void Apply(int player, Move move)
    {
        int sign = Sign(player);
        if (move.From == Bar)
            OnBar[player]--;
        else
            Points[move.From] -= sign;
        if (move.To == Off)
        {
            BorneOff[player]++;
            return;
        }

        if (Points[move.To] == -sign)
        {
            OnBar[1 - player]++;
            Points[move.To] = 0;
        }
        Points[move.To] += sign;
    }

    public List<Move> LegalMoves(int player, List<int> dice)
    {
        var best = new List<Move>();
        int maxUsed = 0;
        var seen = new HashSet<int>();
        for (int i = 0; i < dice.Count; i++)
        {
            int die = dice[i];
            if (!seen.Add(die))
                continue;
            var remaining = new List<int>(dice);
            remaining.RemoveAt(i);
            foreach (Move move in Steps(player, die))
            {
                var next = new BackgammonRules(this);
                next.Apply(player, move);
                int used = 1 + next.MaxMoves(player, remaining);
                if (used < maxUsed)
                    continue;
                if (used > maxUsed)
                {
                    best.Clear();
                    maxUsed = used;
                }
                best.Add(move);
            }
        }
        if (maxUsed == 1 && dice.Count == 2 && dice[0] != dice[1] &&
            best.Exists(move => move.Die == System.Math.Max(dice[0], dice[1])))
            best.RemoveAll(move => move.Die == System.Math.Min(dice[0], dice[1]));
        return best;
    }

    int MaxMoves(int player, List<int> dice)
    {
        int best = 0;
        var seen = new HashSet<int>();
        for (int i = 0; i < dice.Count; i++)
        {
            if (!seen.Add(dice[i]))
                continue;
            var remaining = new List<int>(dice);
            remaining.RemoveAt(i);
            foreach (Move move in Steps(player, dice[i]))
            {
                var next = new BackgammonRules(this);
                next.Apply(player, move);
                best = System.Math.Max(best, 1 + next.MaxMoves(player, remaining));
                if (best == dice.Count)
                    return best;
            }
        }
        return best;
    }

    public int WinMultiplier(int winner)
    {
        int loser = 1 - winner;
        if (BorneOff[loser] > 0)
            return 1;
        if (OnBar[loser] > 0)
            return 3;
        for (int i = 0; i < 6; i++)
            if (Points[Point(winner, i)] * Sign(loser) > 0)
                return 3;
        return 2;
    }
}
