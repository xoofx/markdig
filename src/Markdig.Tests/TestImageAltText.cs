using System.Text.RegularExpressions;

namespace Markdig.Tests;

[TestFixture]
public class TestImageAltText
{
    [Test]
    [TestCase("![](image.jpg)", "")]
    [TestCase("![foo](image.jpg)", "foo")]
    [TestCase("![][1]\n\n[1]: image.jpg", "")]
    [TestCase("![bar][1]\n\n[1]: image.jpg", "bar")]
    [TestCase("![](image.jpg 'title')", "")]
    [TestCase("![foo](image.jpg 'title')", "foo")]
    [TestCase("![][1]\n\n[1]: image.jpg 'title'", "")]
    [TestCase("![bar][1]\n\n[1]: image.jpg 'title'", "bar")]
    public void TestImageHtmlAltText(string markdown, string expectedAltText)
    {
        string html = Markdown.ToHtml(markdown);
        string actualAltText = Regex.Match(html, "alt=\"(.*?)\"").Groups[1].Value;
        Assert.AreEqual(expectedAltText, actualAltText);
    }

    [Test]
    [TestCase("![foo[^1]](image.jpg)\n\n[^1]: bar", "foo", "footnotes")]
    [TestCase("![::foo::](image.jpg)", "foo", "customcontainers")]
    [TestCase("![outer ![inner](clip.mp4)](thumb.png)", "outer inner", "medialinks")]
    [TestCase("![outer ![yt](https://www.youtube.com/watch?v=dQw4w9WgXcQ)](thumb.png)", "outer yt", "medialinks")]
    [TestCase("![outer ![inner](clip.mp4)](thumb.png)", "outer inner", "advanced")]
    [TestCase("![\"AB & C](image.png)\n\n*[\"AB]: label", "&quot;AB &amp; C", "abbreviations")]
    public void TestImageHtmlAltTextWithExtensions(string markdown, string expectedAltText, string extensions)
    {
        var pipeline = new MarkdownPipelineBuilder().Configure(extensions).Build();
        string html = Markdown.ToHtml(markdown, pipeline);
        string actualAltText = Regex.Match(html, "alt=\"(.*?)\"").Groups[1].Value;
        Assert.AreEqual(expectedAltText, actualAltText);
    }
}
