namespace web.Data.Models;

/// <summary>What an amount measures. Amounts of the same kind can be added up (2 dl + 300 ml = 5 dl). Stored as text. The numbers are the old madplan.db's.</summary>
public enum Measure
{
    /// <summary>Volume, counted in millilitres (ml, cl, dl, l, spsk, tsk).</summary>
    Volume = 0,

    /// <summary>Weight, counted in grams (g, kg).</summary>
    Mass = 1,

    /// <summary>Pieces (stk, or no unit at all: "2 løg").</summary>
    Count = 2,

    /// <summary>Anything else ("dåse", "glas", "pakke"), only added up with the same unit.</summary>
    Other = 3,
}
