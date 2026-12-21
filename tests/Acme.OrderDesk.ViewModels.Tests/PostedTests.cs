namespace Acme.OrderDesk.ViewModels.Tests;

/// <summary>
/// ASP.NET's request validation, as the view models apply it: text is refused where a "&lt;" is
/// followed by an ASCII letter, "!", "/" or "?", or a "&amp;" by "#".
/// </summary>
public class PostedTests
{
    [Theory]
    [InlineData("<b>")]
    [InlineData("<B>")]
    [InlineData("Call <Dana>")]
    [InlineData("<!-- note")]
    [InlineData("</")]
    [InlineData("<?xml")]
    [InlineData("&#83;")]
    [InlineData("x&#")]
    [InlineData("<<b")]
    [InlineData("5 < 6 and <b>")]
    public void Text_that_looks_like_markup(string text) => Assert.True(Posted.LooksLikeMarkup(text));

    [Theory]
    [InlineData("")]
    [InlineData("<")]
    [InlineData("a <")]
    [InlineData("5 < 6")]
    [InlineData("<6")]
    [InlineData("<=")]
    [InlineData("<>")]
    [InlineData("<\u00e9")]
    [InlineData("Baker & Sons")]
    [InlineData("&amp;")]
    [InlineData("&")]
    [InlineData("x&")]
    [InlineData("zz' OR 'a' LIKE 'a")]
    public void Text_that_does_not(string text) => Assert.False(Posted.LooksLikeMarkup(text));
}
