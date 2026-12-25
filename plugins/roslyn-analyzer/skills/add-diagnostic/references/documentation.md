# Rule Pages and Help Links

## Location

Every diagnostic has a page; suppressions have none.
A page is `docs/rules/<ID>.md` and the index is `docs/rules/README.md`, both from the repository root.
Create what is not there yet.

## Page and index

Start a page from `examples/rule-doc-template.md` and fill in every section.
The "Violates" and "Fixed" examples are minimal code that compiles and that would trigger and satisfy the rule.
Say in "Rule description" what the arguments of the message are.

The index lists the diagnostics in ID order; start it from `examples/rules-index-template.md`.
The title in a row is the text of the `{Name}Title` resource.

## Help link

```bash
helper doc-url --path "$R" --id CTS1001
```

The command reports the `page` and its `url`, `https://github.com/<owner>/<repository>/blob/main/docs/rules/<ID>.md`.
The owner and the repository come from the `origin` remote, which has to be on github.com.
The branch is always `main`, whatever the default branch or the one that is checked out is called.

An `error` ends the run before anything is written, like any other deviation from the layout.
