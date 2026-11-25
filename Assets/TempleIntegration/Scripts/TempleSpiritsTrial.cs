using System;

// The runes represent a story: dawn, night and the serpent that follows.
// Wrong selections reset the sequence, but never block a retry.
public sealed class TempleSpiritsTrial
{
    public enum Symbol { Sun, Moon, Serpent }
    public enum Result { Wrong, Correct, Solved, Unavailable }
    readonly Symbol[] symbols = { Symbol.Moon, Symbol.Serpent, Symbol.Sun };
    static readonly Symbol[] order = { Symbol.Sun, Symbol.Moon, Symbol.Serpent };
    public int Step { get; private set; }
    public bool Solved { get; private set; }
    public event Action TrialSolved;
    public Symbol GetSymbol(int index)
    {
        if (index < 0 || index >= symbols.Length) throw new ArgumentOutOfRangeException(nameof(index));
        return symbols[index];
    }
    public Result Select(int index)
    {
        if (Solved || index < 0 || index >= symbols.Length) return Result.Unavailable;
        if (symbols[index] != order[Step]) { Step = 0; return Result.Wrong; }
        Step++;
        if (Step != order.Length) return Result.Correct;
        Solved = true; TrialSolved?.Invoke(); return Result.Solved;
    }
}
