namespace Markdig.Tests;

// A footnote is referenced by its own brackets only, not as the label of [text][^1].
[TestFixture]
public class TestFootnotes
{
    private static string FirstParagraph(string markdown)
    {
        var pipeline = new MarkdownPipelineBuilder().UseFootnotes().Build();
        var html = Markdown.ToHtml(markdown, pipeline);
        return html.Split('\n')[0];
    }

    [TestCase("[^1]: Unused", "")]
    [TestCase("Text\n\n[^1]: Unused", "Text")]
    [TestCase("Text[^a]\n\n[^b]: Unused\n\n[^a]: Used", "Text[^a]\n\n[^a]: Used")]
    public void UnusedDefinitionsDoNotChangeHtml(string markdown, string withoutUnused)
    {
        var pipeline = new MarkdownPipelineBuilder().UseFootnotes().Build();
        var expected = Markdown.ToHtml(withoutUnused, pipeline);

        Assert.That(Markdown.ToHtml(markdown, pipeline), Is.EqualTo(expected));
        Assert.That(Markdown.ToHtml(Markdown.Normalize(markdown, pipeline: pipeline), pipeline), Is.EqualTo(expected));
    }

    [Test]
    public void FootnoteDoesNotConsumePrecedingBrackets()
    {
        Assert.That(
            FirstParagraph("Array element [0][^1].\n\n[^1]: x"),
            Is.EqualTo("<p>Array element [0]<a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a>.</p>"));

        Assert.That(
            FirstParagraph("![alt][^1]\n\n[^1]: x"),
            Is.EqualTo("<p>![alt]<a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a></p>"));

        Assert.That(
            FirstParagraph("*[see][^1]*\n\n[^1]: x"),
            Is.EqualTo("<p><em>[see]<a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a></em></p>"));

        Assert.That(
            FirstParagraph("[docs][^1]\n\n[docs]: /u\n\n[^1]: x"),
            Is.EqualTo("<p>[docs]<a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a></p>"));

        Assert.That(
            FirstParagraph("[a [b] c][^1]\n\n[^1]: x"),
            Is.EqualTo("<p>[a [b] c]<a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a></p>"));

        Assert.That(
            FirstParagraph("[nope][][^1]\n\n[^1]: x"),
            Is.EqualTo("<p>[nope][]<a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a></p>"));
    }

    [Test]
    public void UndefinedCollapsedReferenceDoesNotTakeTheFollowingBrackets()
    {
        // As in CommonMark, [][foo] is then a link with an empty text.
        Assert.That(
            FirstParagraph("[nope][][foo]\n\n[foo]: /u"),
            Is.EqualTo("<p>[nope]<a href=\"/u\"></a></p>"));
    }

    [Test]
    public void FootnoteFollowedByBrackets()
    {
        Assert.That(
            FirstParagraph("a[^1][^2]\n\n[^1]: x\n[^2]: y"),
            Is.EqualTo("<p>a<a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a><a id=\"fnref:2\" href=\"#fn:2\" class=\"footnote-ref\"><sup>2</sup></a></p>"));

        Assert.That(
            FirstParagraph("[^1][nope]\n\n[^1]: x"),
            Is.EqualTo("<p><a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a>[nope]</p>"));

        Assert.That(
            FirstParagraph("[^1][foo]\n\n[^1]: x\n\n[foo]: /u"),
            Is.EqualTo("<p><a href=\"/u\">^1</a></p>"));

        Assert.That(
            FirstParagraph("[^1]\n\n[^1]: x"),
            Is.EqualTo("<p><a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a></p>"));

        Assert.That(
            FirstParagraph("[^1][]\n\n[^1]: x"),
            Is.EqualTo("<p><a id=\"fnref:1\" href=\"#fn:1\" class=\"footnote-ref\"><sup>1</sup></a></p>"));
    }
}
