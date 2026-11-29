using TypeForge.Models;
using TypeForge.Theme4_TypeSystem;
using Xunit;

namespace TypeForge.Tests;

/// <summary>Edge cases for the Theme 4 extension-member samples.</summary>
public sealed class ShapeExtensionsTests
{
    [Fact]
    public void AspectRatio_divides_width_by_height()
        => Assert.Equal(2.0, new Rectangle(10, 5).AspectRatio());

    [Theory]
    [InlineData(10, 0)]
    [InlineData(10, -2)]
    [InlineData(-1, 5)]
    [InlineData(double.NaN, 5)]
    [InlineData(5, double.NaN)]
    [InlineData(double.PositiveInfinity, 1)]
    [InlineData(double.PositiveInfinity, double.PositiveInfinity)]
    [InlineData(1e308, 1e-10)]        // finite sides, ratio overflows
    [InlineData(5, double.Epsilon)]
    [InlineData(1, double.PositiveInfinity)]
    public void AspectRatio_rejects_degenerate_rectangles(double width, double height)
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => new Rectangle(width, height).AspectRatio());

    [Fact]
    public void AspectRatio_rejects_a_default_rectangle()
        => Assert.Throws<ArgumentOutOfRangeException>(() => default(Rectangle).AspectRatio());

    [Fact]
    public void LargerOf_returns_the_larger_shape_and_keeps_its_type()
    {
        Circle larger = new Circle(3).LargerOf(new Circle(5));

        Assert.Equal(5, larger.Radius);
    }

    [Fact]
    public void LargerOf_prefers_the_receiver_on_a_tie()
    {
        var a = new Rectangle(2, 8);
        var b = new Rectangle(4, 4);

        Assert.Equal(a, a.LargerOf(b));
    }
}
