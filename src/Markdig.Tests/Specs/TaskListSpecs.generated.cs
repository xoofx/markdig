
// --------------------------------
//            Task Lists
// --------------------------------

using System;
using NUnit.Framework;

namespace Markdig.Tests.Specs.TaskLists
{
    [TestFixture]
    public class TestExtensionsTaskLists
    {
        // # Extensions
        // 
        // Adds support for task lists:
        // 
        // ## TaskLists
        //  
        // A task list item consist of `[ ]` or `[x]` or `[X]` inside a list item (ordered or unordered)
        [Test]
        public void ExtensionsTaskLists_Example001()
        {
            // Example 1
            // Section: Extensions / TaskLists
            //
            // The following Markdown:
            //     - [ ] Item1
            //     - [x] Item2
            //     - [ ] Item3
            //     - Item4
            //
            // Should be rendered as:
            //     <ul class="contains-task-list">
            //     <li class="task-list-item"><input disabled="disabled" type="checkbox" /> Item1</li>
            //     <li class="task-list-item"><input disabled="disabled" type="checkbox" checked="checked" /> Item2</li>
            //     <li class="task-list-item"><input disabled="disabled" type="checkbox" /> Item3</li>
            //     <li>Item4</li>
            //     </ul>

            TestParser.TestSpec("- [ ] Item1\n- [x] Item2\n- [ ] Item3\n- Item4", "<ul class=\"contains-task-list\">\n<li class=\"task-list-item\"><input disabled=\"disabled\" type=\"checkbox\" /> Item1</li>\n<li class=\"task-list-item\"><input disabled=\"disabled\" type=\"checkbox\" checked=\"checked\" /> Item2</li>\n<li class=\"task-list-item\"><input disabled=\"disabled\" type=\"checkbox\" /> Item3</li>\n<li>Item4</li>\n</ul>", "tasklists|advanced", context: "Example 1\nSection Extensions / TaskLists\n");
        }

        // A task is not recognized outside a list item:
        [Test]
        public void ExtensionsTaskLists_Example002()
        {
            // Example 2
            // Section: Extensions / TaskLists
            //
            // The following Markdown:
            //     [ ] This is not a task list
            //
            // Should be rendered as:
            //     <p>[ ] This is not a task list</p>

            TestParser.TestSpec("[ ] This is not a task list", "<p>[ ] This is not a task list</p>", "tasklists|advanced", context: "Example 2\nSection Extensions / TaskLists\n");
        }

        // The marker must be followed by a white space, so a link is not a task:
        [Test]
        public void ExtensionsTaskLists_Example003()
        {
            // Example 3
            // Section: Extensions / TaskLists
            //
            // The following Markdown:
            //     - [X](https://x.com)
            //     - [x][ref]
            //     - [x]done
            //     
            //     [ref]: /url
            //
            // Should be rendered as:
            //     <ul>
            //     <li><a href="https://x.com">X</a></li>
            //     <li><a href="/url">x</a></li>
            //     <li>[x]done</li>
            //     </ul>

            TestParser.TestSpec("- [X](https://x.com)\n- [x][ref]\n- [x]done\n\n[ref]: /url", "<ul>\n<li><a href=\"https://x.com\">X</a></li>\n<li><a href=\"/url\">x</a></li>\n<li>[x]done</li>\n</ul>", "tasklists|advanced", context: "Example 3\nSection Extensions / TaskLists\n");
        }

        // The marker must be at the start of the first paragraph of the list item:
        [Test]
        public void ExtensionsTaskLists_Example004()
        {
            // Example 4
            // Section: Extensions / TaskLists
            //
            // The following Markdown:
            //     - see [x] here
            //     - [x] first
            //     
            //       [x] second
            //
            // Should be rendered as:
            //     <ul class="contains-task-list">
            //     <li><p>see [x] here</p>
            //     </li>
            //     <li class="task-list-item"><p><input disabled="disabled" type="checkbox" checked="checked" /> first</p>
            //     <p>[x] second</p>
            //     </li>
            //     </ul>

            TestParser.TestSpec("- see [x] here\n- [x] first\n\n  [x] second", "<ul class=\"contains-task-list\">\n<li><p>see [x] here</p>\n</li>\n<li class=\"task-list-item\"><p><input disabled=\"disabled\" type=\"checkbox\" checked=\"checked\" /> first</p>\n<p>[x] second</p>\n</li>\n</ul>", "tasklists|advanced", context: "Example 4\nSection Extensions / TaskLists\n");
        }

        // A marker with nothing after it is a task, unless it is a link reference:
        [Test]
        public void ExtensionsTaskLists_Example005()
        {
            // Example 5
            // Section: Extensions / TaskLists
            //
            // The following Markdown:
            //     - [ ]
            //     - [x]
            //
            // Should be rendered as:
            //     <ul class="contains-task-list">
            //     <li class="task-list-item"><input disabled="disabled" type="checkbox" /></li>
            //     <li class="task-list-item"><input disabled="disabled" type="checkbox" checked="checked" /></li>
            //     </ul>

            TestParser.TestSpec("- [ ]\n- [x]", "<ul class=\"contains-task-list\">\n<li class=\"task-list-item\"><input disabled=\"disabled\" type=\"checkbox\" /></li>\n<li class=\"task-list-item\"><input disabled=\"disabled\" type=\"checkbox\" checked=\"checked\" /></li>\n</ul>", "tasklists|advanced", context: "Example 5\nSection Extensions / TaskLists\n");
        }

        [Test]
        public void ExtensionsTaskLists_Example006()
        {
            // Example 6
            // Section: Extensions / TaskLists
            //
            // The following Markdown:
            //     - [ ]
            //     - [x]
            //     
            //     [x]: /url
            //
            // Should be rendered as:
            //     <ul class="contains-task-list">
            //     <li class="task-list-item"><input disabled="disabled" type="checkbox" /></li>
            //     <li><a href="/url">x</a></li>
            //     </ul>

            TestParser.TestSpec("- [ ]\n- [x]\n\n[x]: /url", "<ul class=\"contains-task-list\">\n<li class=\"task-list-item\"><input disabled=\"disabled\" type=\"checkbox\" /></li>\n<li><a href=\"/url\">x</a></li>\n</ul>", "tasklists|advanced", context: "Example 6\nSection Extensions / TaskLists\n");
        }
    }
}
