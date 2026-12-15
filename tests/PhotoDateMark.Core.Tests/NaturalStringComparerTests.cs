using PhotoDateMark.Core;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class NaturalStringComparerTests
{
    [Fact]
    public void SortsEmbeddedNumbersNaturally()
    {
        var values = new[] { "IMG_10.jpg", "IMG_2.jpg", "IMG_1.jpg" };

        Array.Sort(values, NaturalStringComparer.Instance);

        Assert.Equal(["IMG_1.jpg", "IMG_2.jpg", "IMG_10.jpg"], values);
    }
}
