# Extensions

Adds support for task lists:

## TaskLists
 
A task list item consist of `[ ]` or `[x]` or `[X]` inside a list item (ordered or unordered)

```````````````````````````````` example
- [ ] Item1
- [x] Item2
- [ ] Item3
- Item4
.
<ul class="contains-task-list">
<li class="task-list-item"><input disabled="disabled" type="checkbox" /> Item1</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" checked="checked" /> Item2</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" /> Item3</li>
<li>Item4</li>
</ul>
````````````````````````````````

A task is not recognized outside a list item:

```````````````````````````````` example
[ ] This is not a task list
.
<p>[ ] This is not a task list</p>
````````````````````````````````

The marker must be followed by a white space, so a link is not a task:

```````````````````````````````` example
- [X](https://x.com)
- [x][ref]
- [x]done

[ref]: /url
.
<ul>
<li><a href="https://x.com">X</a></li>
<li><a href="/url">x</a></li>
<li>[x]done</li>
</ul>
````````````````````````````````

The marker must be at the start of the first paragraph of the list item:

```````````````````````````````` example
- see [x] here
- [x] first

  [x] second
.
<ul class="contains-task-list">
<li><p>see [x] here</p>
</li>
<li class="task-list-item"><p><input disabled="disabled" type="checkbox" checked="checked" /> first</p>
<p>[x] second</p>
</li>
</ul>
````````````````````````````````

A marker with nothing after it is a task, unless it is a link reference:

```````````````````````````````` example
- [ ]
- [x]
.
<ul class="contains-task-list">
<li class="task-list-item"><input disabled="disabled" type="checkbox" /></li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" checked="checked" /></li>
</ul>
````````````````````````````````

```````````````````````````````` example
- [ ]
- [x]

[x]: /url
.
<ul class="contains-task-list">
<li class="task-list-item"><input disabled="disabled" type="checkbox" /></li>
<li><a href="/url">x</a></li>
</ul>
````````````````````````````````
