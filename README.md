# corpus-cli

A lean, cross-platform command-line tool and local [MCP](https://modelcontextprotocol.io) server for researching the [CatholicCorpus](https://catholiccorpus.org) data with your own AI.

**Status: early scaffold, private.** Nothing is usable yet.

## Approach

Direct Corpus Interaction (DCI): instead of building an embedding index and handing the model a ranked top-k, the tool gives the AI a few small, exact tools over the raw corpus: find, search (text or regex, with context), bounded read, provenance. Every result carries a citation. The tool is read-only. See [AGENTS.md](AGENTS.md) for the design rules.

The corpus is not part of this repository; download it from catholiccorpus.org and point the tool at it with `CORPUS_ROOT`.

## Build

```sh
dotnet build CorpusCli.slnx
dotnet test CorpusCli.slnx
```

Requires the .NET SDK pinned in `global.json`.

## Licence

Code: MIT, see [LICENSE](LICENSE). Corpus texts have their own licences; see the corpus's `LICENSE_NOTES.md`.
