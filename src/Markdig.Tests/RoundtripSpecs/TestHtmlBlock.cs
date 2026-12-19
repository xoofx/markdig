using static Markdig.Tests.TestRoundtrip;

namespace Markdig.Tests.RoundtripSpecs;

[TestFixture]
public class TestHtmlBlock
{
    [TestCase("<br>")]
    [TestCase("<br>\n")]
    [TestCase("<br>\n\n")]
    [TestCase("<div></div>\n\n# h")]
    [TestCase("p\n\n<div></div>\n")]
    [TestCase("<div></div>\n\n# h")]
    public void Test(string value)
    {
        RoundTrip(value);
    }

    [TestCase("- <div>\n  </div>")]
    [TestCase("- <div>\n  x\n")]
    [TestCase("- a\n  <div>\n  x")]
    [TestCase("1. <div>\n    x\n   </div>\n2. b")]
    [TestCase("> - <div>\n>   x")]
    [TestCase("-\t<div>\n\tx")]
    public void TestInListItem(string value)
    {
        RoundTrip(value);
    }
}
