using static Markdig.Tests.TestRoundtrip;

namespace Markdig.Tests.RoundtripSpecs;

[TestFixture]
public class TestSetextHeading
{
    [TestCase("h1\n===")] //3
    [TestCase("h1\n ===")] //3
    [TestCase("h1\n  ===")] //3
    [TestCase("h1\n   ===")] //3
    [TestCase("h1\n=== ")] //3
    [TestCase("h1 \n===")] //3
    [TestCase("h1\\\n===")] //3
    [TestCase("h1\n === ")] //3
    [TestCase("h1\n=== \n")] //3
    [TestCase("h1\n===  \np")] //3
    [TestCase("h1\n---\t\np")] //3
    [TestCase("h1\n -  \r\np")] //1
    [TestCase("h1\nh1 l2\n===")] //3
    [TestCase("h1\n====")] // 4
    [TestCase("h1\n ====")] // 4
    [TestCase("h1\n==== ")] // 4
    [TestCase("h1\n ==== ")] // 4
    [TestCase("h1\n===\nh1\n===")] //3
    [TestCase("\\>h1\n===")] //3
    public void Test(string value)
    {
        RoundTrip(value);
    }

    [TestCase("> h1\n> h1 l2\n> ===")]
    [TestCase("> h1  \n> h1 l2\n> ---\n")]
    [TestCase(">h1\n>h1 l2\n>---")]
    [TestCase("> h1\nh1 l2\n> ===")]
    [TestCase("> h1\n> ===  \n> p")]
    [TestCase("> h1\n> ---\t\r\n>\r\n> p\r\n")]
    [TestCase("- h1\n  ---\t\n  p")]
    [TestCase("1. h1\n   ===  \n\n   p\n")]
    [TestCase("> h1\n> ===  \r> p")]
    [TestCase("\n[a]: /r\nh1\n===  \np")]
    public void TestInQuoteBlock(string value)
    {
        RoundTrip(value);
    }

    [TestCase("h1\r===")]
    [TestCase("h1\n===")]
    [TestCase("h1\r\n===")]

    [TestCase("h1\r===\r")]
    [TestCase("h1\n===\r")]
    [TestCase("h1\r\n===\r")]

    [TestCase("h1\r===\n")]
    [TestCase("h1\n===\n")]
    [TestCase("h1\r\n===\n")]

    [TestCase("h1\r===\r\n")]
    [TestCase("h1\n===\r\n")]
    [TestCase("h1\r\n===\r\n")]

    [TestCase("h1\n===\n\n\nh2---\n\n")]
    [TestCase("h1\r===\r\r\rh2---\r\r")]
    [TestCase("h1\r\n===\r\n\r\n\r\nh2---\r\n\r\n")]
    public void TestNewline(string value)
    {
        RoundTrip(value);
    }

    [TestCase("> h1\n  ---")]
    [TestCase("> h1\n  ===")]
    [TestCase("> h1\n h1 l2\n  ---")]
    [TestCase(">  h1\n> ---")]
    [TestCase("-\n   h1\n  ---")]
    public void TestUnderlineInContainers(string value)
    {
        RoundTrip(value);
    }
}
