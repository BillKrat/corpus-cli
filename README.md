# corpus-cli

A lean, cross-platform command-line tool and local [MCP](https://modelcontextprotocol.io) server for researching the [CatholicCorpus](https://catholiccorpus.org) data with your own AI. It is read-only, every result carries a citation, and the corpus stays on your machine.

**Status: version 0.1.1 released.** `corpus search`, `list`, `read` and `provenance` work and are tested (230 tests), and `corpus mcp` serves the same four tools to an AI client over stdio. **Not a developer?** Download the one-click Claude Desktop extension and a Douay-Rheims starter pack from the [latest release](https://github.com/BillKrat/corpus-cli/releases/latest) and follow the [install guide](https://www.global-webnet.com/post/corpus-cli-one-click-install). Developers: the [walkthrough](https://www.global-webnet.com/post/corpus-cli-ask-a-question-in-ten-minutes) builds it from source. Unsigned; tested on Windows 11 and Apple-silicon macOS only. A SQLite index is a possible later addition, not built.

## The idea

Direct Corpus Interaction (DCI): instead of building an embedding index and handing the model a ranked top-k, give the AI a few small, exact tools over the raw corpus and let it search, read and verify in a loop.

```mermaid
flowchart LR
  Q[Question] --> M[Model plans a step]
  M --> T[Tool: list, search or read]
  T --> C[(Corpus files)]
  C --> O[Bounded result with citation]
  O --> M
  M --> A[Answer with citations]
```

Why DCI first, and where it stops being the right choice, is covered in the first post below. The design rules are in [AGENTS.md](AGENTS.md).

## Try it

The corpus is not part of this repository. Download it from catholiccorpus.org, extract the text layer, and point the tool at that folder:

macOS or Linux, from the repository folder:

```sh
export CORPUS_ROOT=/path/to/text
dotnet build CorpusCli.slnx -c Release
dotnet src/CorpusCli.Host/bin/Release/net10.0/corpus.dll search "per se notum" --scope 01_git_repos -C 1 -m 5
```

Windows (PowerShell), from the repository folder:

```powershell
$env:CORPUS_ROOT = 'C:\path\to\text'
dotnet build CorpusCli.slnx -c Release
dotnet .\src\CorpusCli.Host\bin\Release\net10.0\corpus.dll search "per se notum" --scope 01_git_repos -C 1 -m 5
```

The examples below say `corpus` for short. In PowerShell, `function corpus { dotnet .\src\CorpusCli.Host\bin\Release\net10.0\corpus.dll @args }` defines it until you close the terminal; in a POSIX shell use `alias corpus='dotnet src/CorpusCli.Host/bin/Release/net10.0/corpus.dll'`.

| Option | Meaning |
|---|---|
| `--regex` | the query is a regular expression (case ignored unless `--exact`) |
| `--exact` | match case and accents exactly; by default case, accents and ligatures (ae, oe, ss, long s, final sigma) are ignored |
| `-s`, `--scope <path>` | search only this corpus-relative folder or file, such as `05_ccel` |
| `-C`, `--context <n>` | lines of context around each match (default 2, up to 10) |
| `-m`, `--max <n>` | most matching lines shown (default 50, up to 200) |
| `--max-chars <n>` | character budget for the whole result (default 20,000, up to 100,000) |

Matches print like `grep -n` (`path:line:text`) on standard output. The summary, with totals, files scanned and elapsed time, goes to standard error. Exit codes: 0 ok, 2 bad request, 3 not found, 4 corpus not readable, 1 unexpected, 130 cancelled.

The other three commands complete the research loop:

```sh
corpus list [path] [--max n]                       # folders end in /, documents show their size
corpus read <path> [-n <start>] [-l <lines>]       # a bounded window of one document, as path:line:text
corpus provenance <path>                           # source and licence from the nearest sidecar, or "unknown"
```

`read` numbers lines exactly as `search` does, is limited to 500 lines per call, and says which line to continue from. `provenance` reads the nearest `name.source.json` or `_source.json` (up to the corpus root) and prints only what it states; a document with no sidecar is reported as unknown, never assumed to be public domain.

## Use it from an AI client (MCP)

`corpus mcp` runs a read-only [MCP](https://modelcontextprotocol.io) server on standard input and output, so an AI client can call the tools itself. Point your client at the executable and set `CORPUS_ROOT`; most clients accept a block like this (the file name and wrapper differ by client):

```json
{
  "mcpServers": {
    "corpus": {
      "command": "dotnet",
      "args": ["/path/to/corpus-cli/src/CorpusCli.Host/bin/Release/net10.0/corpus.dll", "mcp"],
      "env": { "CORPUS_ROOT": "/path/to/text" }
    }
  }
}
```

On Windows use forward slashes in the JSON (`"C:/path/to/corpus-cli/src/CorpusCli.Host/bin/Release/net10.0/corpus.dll"`, `"C:/path/to/text"`) or escape each backslash as `\\`.

| Tool | Arguments (first is required) |
|---|---|
| `corpus_list` | `path`, `maxEntries`, `maxCharacters` (path optional: none lists the collections) |
| `corpus_search` | `query`, `regex`, `exact`, `scope`, `contextLines`, `maxMatches`, `maxCharacters` |
| `corpus_read` | `path`, `startLine`, `lineCount`, `maxCharacters` |
| `corpus_provenance` | `path` |

All four are declared read-only and return the same bounded, cited text as the commands. Standard output carries protocol messages only; the one status line goes to standard error. Details are in post 005.

## How it is built

Five layers, one coarse request and response, and a data layer behind an interface so it can be swapped by changing one registration. The build enforces the layering: the architecture tests fail when a reference breaks the allowed graph.

```mermaid
flowchart TD
  H[Host: composition root] --> CLI[Cli: console view and commands]
  H --> MCP[Mcp: tools, views and stdio server]
  CLI --> P[Presenters: view models and view interfaces]
  MCP --> P
  P --> B[Bll: validation and budgets]
  B --> D[Dal: file system now, index later]
  P --> C[Core: messages, entities, contracts]
  B --> C
  D --> C
```

| Project | Responsibility |
|---|---|
| `CorpusCli.Core` | records, exceptions, `ICorpusBll`, `ICorpusDal`; references nothing |
| `CorpusCli.Bll` | request rules, limits, result budget |
| `CorpusCli.Dal.FileSystem` | parallel scan, document reader, folder lister, sidecar reader, folding, root-folder sandbox |
| `CorpusCli.Presenters` | one presenter per use case (search, read, list, provenance), view models and view interfaces, expected-failure handling, shared text escaping |
| `CorpusCli.Cli` | console views, argument parsers, exit codes |
| `CorpusCli.Mcp` | the four tools, their reply views, and the stdio server (official `ModelContextProtocol` SDK, Apache-2.0) |
| `CorpusCli.Host` | the `corpus` executable; wires everything together |

## What we measured

On the 5,269 public-domain text files (about 2 GB), reached over a shared folder from a virtual machine, searching for one phrase with 914 matching lines:

| Approach | Time |
|---|---|
| file-system Dal, Release build | 6.3 s |
| file-system Dal, Debug build | about 9 s |
| reading every file once, no matching | about 12 s |
| SQLite FTS5 index (experiment) | 15 to 30 ms, with an index of 4.7 GB |

On that disk path the scan is limited by reading files, not by matching. These are single-machine timings, not general benchmarks. The decision they led to is in AGENTS.md: the scan stays the default and the reference for correctness, and an index becomes a second Dal behind the same interface.

## Teaching posts

The design is explained as it is built, in [docs/blog](docs/blog/README.md). They are written for the blog at [global-webnet.com](https://www.global-webnet.com) and kept in this repository next to the code they describe.

| # | Post | What it covers |
|---|---|---|
| 001 | [Retrieval for AI research: RAG, DCI, and what we are building](docs/blog/001-rag-vs-dci.md) | RAG versus DCI, what the DCI paper reports and where it is weak, the first scan measurements |
| 002 | [One question, five layers: the design behind corpus-cli](docs/blog/002-layered-design.md) | the layers, the single request/response seam, presenters and views, rules as tests |
| 003 | [Building search for Latin, Greek and English: rules, tests and real numbers](docs/blog/003-building-search.md) | matching rules, limits, the test suite, scan versus index measurements |
| 004 | [Search, read, verify: giving an AI the tools to check its own citations](docs/blog/004-search-read-provenance.md) | `list`, `read` and `provenance`, sidecar lookup, why unknown stays unknown |
| 005 | [Giving an AI client the tools directly: a read-only MCP server for the corpus](docs/blog/005-mcp-server.md) | `corpus mcp`, the four tools, one presenter for two views, stdout rules, how it was tested |
| 006 | [What corpus-cli can do today: a hands-on tour, with the tests we ran](docs/blog/006-what-it-can-do-today.md) | every command with real output, how it was tested, and what it does not do yet |

The posts are drafts until the tool is complete and tested; they will be revised then.

## Where we are going

```mermaid
flowchart LR
  A[search, list, read, provenance: built and tested] --> C[MCP server: built and tested]
  C --> D[SQLite FTS5 Dal, checked against the scan]
  D --> E[Tested end to end, then a contribution to the CatholicCorpus project]
```

| Step | State |
|---|---|
| `search` (literal, regex, folding, scope, caps, citations) | done |
| `list`, `read`, `provenance` | done |
| MCP server (stdio, `corpus mcp`) | done; the same presenters with a new view; 220 tests in total |
| SQLite FTS5 Dal | parked until real use needs it; built outside the repo, must return the same lines as the scan on the same queries |
| Contribution upstream | after everything above is tested and proven here |

Open design questions are tracked in the decisions list in [AGENTS.md](AGENTS.md).

## Build and test

```sh
dotnet build CorpusCli.slnx
dotnet test CorpusCli.slnx
```

Requires the .NET SDK pinned in `global.json`. Warnings are errors.

## Licence

Code: MIT, see [LICENSE](LICENSE). Corpus texts have their own licences; see the corpus's `LICENSE_NOTES.md`.
