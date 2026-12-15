namespace PhotoDateMark.Core;

public sealed class NaturalStringComparer : IComparer<string>
{
    public static NaturalStringComparer Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        var ix = 0;
        var iy = 0;
        while (ix < x.Length && iy < y.Length)
        {
            if (char.IsDigit(x[ix]) && char.IsDigit(y[iy]))
            {
                var startX = ix;
                var startY = iy;
                while (ix < x.Length && char.IsDigit(x[ix]))
                {
                    ix++;
                }

                while (iy < y.Length && char.IsDigit(y[iy]))
                {
                    iy++;
                }

                var numberX = x[startX..ix].TrimStart('0');
                var numberY = y[startY..iy].TrimStart('0');
                var lengthCompare = numberX.Length.CompareTo(numberY.Length);
                if (lengthCompare != 0)
                {
                    return lengthCompare;
                }

                var numberCompare = string.Compare(numberX, numberY, StringComparison.Ordinal);
                if (numberCompare != 0)
                {
                    return numberCompare;
                }

                continue;
            }

            var compare = char.ToUpperInvariant(x[ix]).CompareTo(char.ToUpperInvariant(y[iy]));
            if (compare != 0)
            {
                return compare;
            }

            ix++;
            iy++;
        }

        return x.Length.CompareTo(y.Length);
    }
}
