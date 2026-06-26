using SportInsight.Core.Common;
using Xunit;

namespace SportInsight.Tests;

public class SlugTests
{
    [Theory]
    [InlineData("Hello World", "hello-world")]
    [InlineData("  Multiple   Spaces  ", "multiple-spaces")]
    [InlineData("Special!@#$%Chars", "special-chars")]
    [InlineData("Trailing---hyphens---", "trailing-hyphens")]
    [InlineData("VO2 Max", "vo2-max")]
    public void Generate_produces_expected_slug(string input, string expected)
    {
        Assert.Equal(expected, Slug.Generate(input));
    }

    [Fact]
    public void Generate_keeps_cjk_characters()
    {
        Assert.Equal("運動科學", Slug.Generate("運動科學"));
    }

    [Fact]
    public void Generate_returns_nonempty_for_blank_input()
    {
        Assert.False(string.IsNullOrWhiteSpace(Slug.Generate("")));
        Assert.False(string.IsNullOrWhiteSpace(Slug.Generate("   ")));
    }

    [Fact]
    public void Generate_is_deterministic_for_same_text()
    {
        Assert.Equal(Slug.Generate("Recovery & Sleep"), Slug.Generate("Recovery & Sleep"));
    }
}
