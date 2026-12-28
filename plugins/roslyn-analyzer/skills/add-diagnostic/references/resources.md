# String Resources (resx)

## Entries

| Resource name | Used by | Content |
|---------------|---------|---------|
| `{Name}Title` | `DiagnosticDescriptor.title` | Short phrase, no trailing period |
| `{Name}Message` | `DiagnosticDescriptor.messageFormat` | One sentence with `{0}` placeholders, no trailing period |
| `{Name}Description` | `DiagnosticDescriptor.description` | Full sentence(s) ending with punctuation |
| `{Name}Justification` | `SuppressionDescriptor.justification` (suppressions only) | Full sentence |

`{Name}` is the ID constant name (`DisposableFieldShouldBeDisposed`), not the value.

## Languages

Add every entry to the neutral file and to each culture file, translated.
The neutral file is in American English, whatever language the request is in.
Its strings and comments consist of ASCII characters only.
This goes for every kind of character: write an ASCII equivalent instead, for example `-` for a dash, `"` for a curly quote, `...` for an ellipsis, `->` for an arrow or `>=` for `≥`, and reword the text when there is none.

Two things are the same in every language: the placeholders, and the `'` around a placeholder or a name from the code, such as `'{0}'` or `'Dispose'`.
Other quotes and the punctuation are part of the translation and follow the language: `"hello"` becomes `「こんにちは」` in Japanese.

Never put the text of another language into a culture file, where it looks translated and stays that way.
When a translation cannot be written with confidence, leave the entry out of that file, which then falls back to the neutral text, and say so in the report.

## Adding entries

Write the entries of each culture to a UTF-8 JSON file (`examples/resx-entries.json`, `examples/resx-entries.ja.json`) and run the command once per resx file:

```bash
helper add-resx-entries --resx "$R/src/A/Resources.resx" --entries "$S/entries.json"
helper add-resx-entries --resx "$R/src/A/Resources.ja.resx" --entries "$S/entries.ja.json"
```

The command

- takes only entries named after an ID in the definition files, so the ID constant has to be there first;
- takes only JSON strings for `name`, `value` and `comment`, never an array of lines or an object;
- keeps the entries in the order of the IDs, diagnostics before suppressions, and within one ID as Title, Message, Description;
- leaves an entry that is already there alone and lists it under `skipped`;
- follows the indentation of the file, ends the lines it adds with LF, and writes the file as UTF-8 without a byte order mark, whatever it was read as;
- leaves the file untouched and exits with 1 when the file is not a valid resx or an entry cannot be written.

The JSON file has served its purpose once the command has added its entries.
To correct an entry after that, edit the resx file itself: running the command again would skip the entry and leave the old text.

A file whose bytes do not match the encoding it declares cannot be read.
It is for the user to save as UTF-8; decoding it some other way would damage the text.

## Placeholder comments

A translator sees only the string, so `Field '{0}' is IDisposable but is never disposed` gives no hint about what `{0}` holds or whether the order can change in another language.
The neutral file carries that information in the `comment` field of each entry that has a placeholder:

```json
{
  "name": "CancellationTokenShouldBeForwardedMessage",
  "value": "Forward the cancellation token '{0}' to the call to '{1}'",
  "comment": "{0} is the cancellation token parameter name. {1} is the name of the method being called."
}
```

Rules:

- One sentence per placeholder, in numeric order, naming what the argument holds, not its type (`{0} is the field name`, not `{0} is a string`).
  Say which symbol it comes from when that is not obvious from the message.
- Neutral file only.
  Satellite files get no comments: the comment describes the source string, and duplicating it into every culture leaves copies to drift.
- No placeholder, no comment.
  `Title` and `Description` usually take none.
- The comment is not written into `AnalyzerReleases.*.md` or the documentation page; those describe the rule, not its message arguments.
  It does, however, match the argument-order comment placed above the descriptor, so keep the two consistent.

## Creating the resx file

A project without `Resources.resx` gets one in the project directory:

```xml
<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype">
    <value>text/microsoft-resx</value>
  </resheader>
  <resheader name="version">
    <value>2.0</value>
  </resheader>
  <resheader name="reader">
    <value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
  </resheader>
  <resheader name="writer">
    <value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
  </resheader>
</root>
```

Create culture files only when the user asks for a language.
The project file needs no change: the SDK embeds the file, and `Microsoft.CodeAnalysis.ResxSourceGenerator` generates the class during the build.

The class, `Resources`, is not in the repository, so an editor shows it as undefined until the first build.
There is no `Resources.Designer.cs`.
