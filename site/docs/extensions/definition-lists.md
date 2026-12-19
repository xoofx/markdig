---
title: Definition lists
---

# Definition lists

Enable with `.UseDefinitionLists()` (included in `UseAdvancedExtensions()`).

Definition lists render as `<dl>` / `<dt>` / `<dd>` HTML elements. Inspired by [PHP Markdown Extra](https://michelf.ca/projects/php-markdown/extra/#def-list).

## Syntax

A definition list consists of terms followed by their definitions. Definitions are
prefixed with `:` or `~`, followed by at least one space or tab. A single space is
enough:

```markdown
Term 1
: Definition of term 1.

Term 2
: Definition of term 2.
~ Another definition of term 2.
```

Term 1
: Definition of term 1.

Term 2
: Definition of term 2.
~ Another definition of term 2.

## Multi-line definitions

Definitions can span multiple lines and contain block-level content:

```markdown
Apple
:   A fruit that grows on trees.

    Apples come in many varieties including
    Granny Smith and Fuji.

Orange
:   A citrus fruit.
```

Apple
:   A fruit that grows on trees.

    Apples come in many varieties including
    Granny Smith and Fuji.

Orange
:   A citrus fruit.

## Multiple terms per definition

```markdown
Term A
Term B
:   Shared definition for both terms.
```

Term A
Term B
:   Shared definition for both terms.

## HTML output

```html
<dl>
  <dt>Term 1</dt>
  <dd>Definition of term 1.</dd>
  <dt>Term 2</dt>
  <dd>Definition of term 2.</dd>
  <dd>Another definition of term 2.</dd>
</dl>
```

## Rules

- There must be a blank line before the first term; otherwise every line of the
  preceding paragraph also becomes a term.
- The `:` or `~` marker must be followed by at least one space or tab.
- A line following the definition text without a blank line continues it, even if
  it is not indented.
- After a blank line, additional paragraphs or blocks of a definition must be
  indented by at least four spaces or a tab, whatever the width of the marker.
- A line beginning with `:` or `~` that is not a valid definition marker keeps
  that character, whether it continues the current definition or starts a new term.
- Link reference definitions (`[label]: url`) are not terms and do not separate a term from
  its definition or one item of the list from the next. A `:` line that follows only link
  reference definitions is not a definition.
