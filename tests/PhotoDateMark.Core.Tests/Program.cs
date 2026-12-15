using PhotoDateMark.Core;

var style = new WatermarkStyle();

AssertEqual("yyyy/MM/dd HH:mm:ss", style.DateTimeFormat);
AssertEqual(0.03, style.FontSizeRatioOfShortSide);
AssertEqual(0.02, style.HorizontalMarginRatio);
AssertEqual(0.02, style.VerticalMarginRatio);

Console.WriteLine("All PhotoDateMark.Core skeleton tests passed.");
return 0;

static void AssertEqual<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
    }
}
