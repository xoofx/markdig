---
title: Task lists
---

# Task lists

Enable with `.UseTaskLists()` (included in `UseAdvancedExtensions()`).

Task lists add checkbox-style list items, inspired by [GitHub task lists](https://docs.github.com/en/get-started/writing-on-github/working-with-advanced-formatting/about-task-lists).

## Syntax

Start a list item with `[ ]` (unchecked) or `[x]`/`[X]` (checked):

```markdown
- [x] Write documentation
- [x] Implement feature
- [ ] Write tests
- [ ] Release
```

- [x] Write documentation
- [x] Implement feature
- [ ] Write tests
- [ ] Release

The marker must begin the first paragraph of the list item. Separate it from any following content with whitespace. A bare `[x]` resolves to a link if a matching reference is defined; add a space after the marker to keep an empty task. For example, `- [x](https://example.com)` is a link and `- [x]done` is plain text.

## In ordered lists

Task lists also work with ordered list items:

```markdown
1. [x] First task
2. [ ] Second task
3. [ ] Third task
```

1. [x] First task
2. [ ] Second task
3. [ ] Third task

## HTML output

Checked items render as `<input type="checkbox" disabled checked />`, unchecked items as `<input type="checkbox" disabled />`:

```html
<ul class="contains-task-list">
  <li class="task-list-item"><input type="checkbox" disabled checked /> Write docs</li>
  <li class="task-list-item"><input type="checkbox" disabled /> Write tests</li>
</ul>
```
