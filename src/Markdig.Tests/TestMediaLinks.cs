using System.Text.RegularExpressions;

using Markdig.Extensions.MediaLinks;
using Markdig.Renderers;

namespace Markdig.Tests;

[TestFixture]
public class TestMediaLinks
{
    private MarkdownPipeline GetPipeline(MediaOptions options = null)
    {
        return new MarkdownPipelineBuilder()
             .UseMediaLinks(options)
             .Build();
    }

    private MarkdownPipeline GetPipelineWithBootstrap(MediaOptions options = null)
    {
        return new MarkdownPipelineBuilder()
            .UseBootstrap()
            .UseMediaLinks(options)
            .Build();
    }

    [Test]
    [TestCase("![static mp4](https://sample.com/video.mp4)", "<p><video width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"https://sample.com/video.mp4\"></source></video></p>\n")]
    [TestCase("![static mp4](//sample.com/video.mp4)", "<p><video width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"//sample.com/video.mp4\"></source></video></p>\n")]
    [TestCase(@"![youtube short](https://www.youtube.com/shorts/6BUptHVuvyI?feature=share)", "<p><iframe src=\"https://www.youtube.com/embed/6BUptHVuvyI\" class=\"youtubeshort\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    [TestCase(@"![youtube.com](https://www.youtube.com/watch?v=mswPy5bt3TQ)", "<p><iframe src=\"https://www.youtube.com/embed/mswPy5bt3TQ\" class=\"youtube\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    [TestCase("![yandex.ru](https://music.yandex.ru/album/411845/track/4402274)", "<p><iframe src=\"https://music.yandex.ru/iframe/#track/4402274/411845/\" class=\"yandex\" width=\"500\" height=\"281\" frameborder=\"0\"></iframe></p>\n")]
    [TestCase("![vimeo](https://vimeo.com/8607834)", "<p><iframe src=\"https://player.vimeo.com/video/8607834\" class=\"vimeo\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    [TestCase("![vimeo](https://vimeo.com/76979871/8272103f6e)", "<p><iframe src=\"https://player.vimeo.com/video/76979871?h=8272103f6e\" class=\"vimeo\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    [TestCase("![vimeo](https://vimeo.com/channels/staffpicks/8607834)", "<p><iframe src=\"https://player.vimeo.com/video/8607834\" class=\"vimeo\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    [TestCase("![ok.ru](https://ok.ru/video/26870090463)", "<p><iframe src=\"https://ok.ru/videoembed/26870090463\" class=\"odnoklassniki\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    [TestCase("![ok.ru](//ok.ru/video/26870090463)", "<p><iframe src=\"https://ok.ru/videoembed/26870090463\" class=\"odnoklassniki\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    public void TestBuiltInHosts(string markdown, string expected)
    {
        string html = Markdown.ToHtml(markdown, GetPipeline());
        Assert.AreEqual(expected, html);
    }

    [TestCase("https://www.youtube.com/watch?v=mswPy5bt3TQ&t=100", "?start=100")]
    [TestCase("https://www.youtube.com/watch?v=mswPy5bt3TQ&t=100s", "?start=100")]
    [TestCase("https://www.youtube.com/watch?v=mswPy5bt3TQ&t=1m40s", "?start=100")]
    [TestCase("https://www.youtube.com/watch?t=1h2m3s&v=mswPy5bt3TQ", "?start=3723")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=100s", "?start=100")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=2m", "?start=120")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=1h30", "?start=3630")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=", "")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=s", "")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=1x", "")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=99999999999999999999", "")]
    [TestCase("https://youtu.be/mswPy5bt3TQ?t=2000000000m", "")]
    public void TestYouTubeStartTime(string url, string expectedQuery)
    {
        string html = Markdown.ToHtml($"![video]({url})", GetPipeline());
        Assert.That(html, Does.StartWith($"<p><iframe src=\"https://www.youtube.com/embed/mswPy5bt3TQ{expectedQuery}\" "));
    }

    [TestCase("![static video relative path](./video.mp4)",
        "<p><video width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"./video.mp4\"></source></video></p>\n")]
    [TestCase("![static audio relative path](./audio.mp3)",
        "<p><audio width=\"500\" controls=\"\"><source type=\"audio/mpeg\" src=\"./audio.mp3\"></source></audio></p>\n")]
    public void TestBuiltInHostsWithRelativePaths(string markdown, string expected)
    {
        string html = Markdown.ToHtml(markdown, GetPipeline());
        Assert.AreEqual(expected, html);
    }

    [TestCase("![v](x\"onerror=\"alert(1)\".mp4)",
        "<p><video width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"x%22onerror=%22alert(1)%22.mp4\"></source></video></p>\n")]
    [TestCase("![v](<x\" onerror=\"alert(1)\" data-x=\".mp4>)",
        "<p><video width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"x%22%20onerror=%22alert(1)%22%20data-x=%22.mp4\"></source></video></p>\n")]
    [TestCase("![v](https://example.com/x\"onerror=\"alert(1)\".mp4)",
        "<p><video width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"https://example.com/x%22onerror=%22alert(1)%22.mp4\"></source></video></p>\n")]
    [TestCase("![v](<my \"best\" clip.mp3>)",
        "<p><audio width=\"500\" controls=\"\"><source type=\"audio/mpeg\" src=\"my%20%22best%22%20clip.mp3\"></source></audio></p>\n")]
    public void TestAudioVideoSourceIsEscaped(string markdown, string expected)
    {
        string html = Markdown.ToHtml(markdown, GetPipeline());
        Assert.AreEqual(expected, html);
    }

    [Test]
    public void TestAudioVideoSourceGoesThroughLinkRewriter()
    {
        var pipeline = GetPipeline();
        var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer) { LinkRewriter = url => "https://cdn.example.com/" + url };
        pipeline.Setup(renderer);

        renderer.Render(Markdown.Parse("![clip](video.mp4)", pipeline));
        writer.Flush();

        Assert.That(writer.ToString(), Contains.Substring("src=\"https://cdn.example.com/video.mp4\""));
    }
    
    private class TestHostProvider : IHostProvider
    {
        public string Class { get; } = "regex";
        public bool AllowFullScreen { get; }

        public bool TryHandle(Uri mediaUri, bool isSchemaRelative, out string iframeUrl)
        {
            iframeUrl = null;
            var uri = isSchemaRelative ? "//" + mediaUri.GetComponents(UriComponents.AbsoluteUri & ~UriComponents.Scheme, UriFormat.UriEscaped) : mediaUri.ToString();
            if (!matcher.IsMatch(uri))
                return false;
            iframeUrl = matcher.Replace(uri, replacement);
            return true;
        }

        private Regex matcher;
        private string replacement;

        public TestHostProvider(string provider, string replace)
        {
            matcher = new Regex(provider);
            replacement = replace;
        }
    }

    [Test]
    [TestCase("![p1](https://sample.com/video.mp4)", "<p><iframe src=\"https://example.com/video.mp4\" class=\"regex\" width=\"500\" height=\"281\" frameborder=\"0\"></iframe></p>\n", @"^https?://sample.com/(.+)$", @"https://example.com/$1")]
    [TestCase("![p1](//sample.com/video.mp4)", "<p><iframe src=\"https://example.com/video.mp4\" class=\"regex\" width=\"500\" height=\"281\" frameborder=\"0\"></iframe></p>\n", @"^//sample.com/(.+)$", @"https://example.com/$1")]
    [TestCase("![p1](https://sample.com/video.mp4)", "<p><iframe src=\"https://example.com/video.mp4?token=aaabbb\" class=\"regex\" width=\"500\" height=\"281\" frameborder=\"0\"></iframe></p>\n", @"^https?://sample.com/(.+)$", @"https://example.com/$1?token=aaabbb")]
    public void TestCustomHostProvider(string markdown, string expected, string provider, string replace)
    {
        string html = Markdown.ToHtml(markdown, GetPipeline(new MediaOptions
        {
            Hosts =
            {
                new TestHostProvider(provider, replace),
            }
        }));
        Assert.AreEqual(html, expected);
    }

    [Test]
    [TestCase("![static mp4](//sample.com/video.mp4)", "<p><video width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"//sample.com/video.mp4\"></source></video></p>\n", "")]
    [TestCase(@"![youtube.com](https://www.youtube.com/watch?v=mswPy5bt3TQ)", "<p><iframe src=\"https://www.youtube.com/embed/mswPy5bt3TQ\" class=\"youtube\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n", "")]
    [TestCase("![static mp4](//sample.com/video.mp4)", "<p><video class=\"k\" width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"//sample.com/video.mp4\"></source></video></p>\n", "k")]
    [TestCase(@"![youtube.com](https://www.youtube.com/watch?v=mswPy5bt3TQ)", "<p><iframe src=\"https://www.youtube.com/embed/mswPy5bt3TQ\" class=\"k youtube\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n", "k")]
    public void TestCustomClass(string markdown, string expected, string klass)
    {
        string html = Markdown.ToHtml(markdown, GetPipeline(new MediaOptions
        {
            Class = klass,
        }));
        Assert.AreEqual(html, expected);
    }

    [Test]
    [TestCase("![static mp4](//sample.com/video.mp4)", "<p><video class=\"img-fluid\" width=\"500\" height=\"281\" controls=\"\"><source type=\"video/mp4\" src=\"//sample.com/video.mp4\"></source></video></p>\n")]
    [TestCase(@"![youtube.com](https://www.youtube.com/watch?v=mswPy5bt3TQ)", "<p><iframe src=\"https://www.youtube.com/embed/mswPy5bt3TQ\" class=\"img-fluid youtube\" width=\"500\" height=\"281\" frameborder=\"0\" allowfullscreen=\"\"></iframe></p>\n")]
    public void TestWithBootstrap(string markdown, string expected)
    {
        string html = Markdown.ToHtml(markdown, GetPipelineWithBootstrap());
        Assert.AreEqual(html, expected);
    }
}
