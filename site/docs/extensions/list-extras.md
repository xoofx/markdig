---
title: List extras
---

# List extras

Enable with `.UseListExtras()` (included in `UseAdvancedExtensions()`).

This extension adds support for additional ordered list item types beyond the standard numeric `1.` markers.

## Alpha lists

Use lowercase or uppercase letters followed by `.`:

```markdown
a. First item
b. Second item
c. Third item
```

a. First item
b. Second item
c. Third item

### Uppercase

```markdown
A. First item
B. Second item
C. Third item
```

A. First item
B. Second item
C. Third item

## Roman numeral lists

Use lowercase or uppercase Roman numerals followed by `.`:

```markdown
i. First item
ii. Second item
iii. Third item
iv. Fourth item
```

i. First item
ii. Second item
iii. Third item
iv. Fourth item

### Uppercase Roman

```markdown
I. First item
II. Second item
III. Third item
```

I. First item
II. Second item
III. Third item

## Normalization

Pass the same pipeline to `Markdown.Normalize` to keep the list type, case, starting value, and delimiter (`.` or `)`). As with decimal lists, Markdig renumbers from the start: `iv. Fourth` followed by `ix. Fifth` becomes `iv. Fourth` followed by `v. Fifth`.

List extras accepts single letters and Roman numerals made of `I`, `V`, and `X` (or their lowercase equivalents). Beyond `Z` or `XXXIX`, Markdig uses each remaining item's parsed value instead of continuing the sequence. For example, 40 is written as `XXXX`, not `XL`. A Roman list immediately after a non-Roman list uses `IIIII` or `VV` for a starting value of 5 or 10 so the marker isn't read as a single letter.

With `.EnableTrackTrivia()`, `RoundtripRenderer` preserves each original marker, including repeated letters and Roman numeral spellings such as `iiii.`.

## HTML output

The `type` attribute is set on the `<ol>` element:

```html
<ol type="a">
  <li>First item</li>
  <li>Second item</li>
</ol>
```

{.table}
| Marker | HTML `type` |
|---|---|
| `a.` | `a` |
| `A.` | `A` |
| `i.` | `i` |
| `I.` | `I` |
