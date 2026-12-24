# Rule Pages and Help Links

## When to write a page

Propose one for every diagnostic, with its path.
Only the user's no, or a request that already says so, leaves the rule without a page, and then `helpLinkUri` is left out.
Suppressions get no page.

## Location

A page is `docs/rules/<ID>.md` and the index is `docs/rules/README.md`, both from the repository root.
Create what is not there yet.

## Page and index

Start a page from `examples/rule-doc-template.md` and fill in every section.
The "Violates" and "Fixed" examples are minimal code that compiles and that would trigger and satisfy the rule.
Say in "Rule description" what the arguments of the message are.

The index lists the diagnostics in ID order; start it from `examples/rules-index-template.md`.
The title in a row is the text of the `{Name}Title` resource.
A diagnostic without a page gets a row without a link.

## Help link

```bash
helper doc-url --path "$R" --id CTS1001
```

The command reports the `page` and its `url`, `https://github.com/<owner>/<repository>/blob/<branch>/docs/rules/<ID>.md`.
The owner and the repository come from the `origin` remote, which has to be on github.com.
The branch is the default branch of the remote, never the one that is checked out, since a link to that dies with the branch.

An `error` ends the run before anything is written, like any other deviation from the layout.
