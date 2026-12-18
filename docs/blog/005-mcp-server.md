---
title: "Giving an AI client the tools directly: a read-only MCP server for the corpus"
slug: corpus-mcp-server-tools
description: "How corpus-cli exposes search, read, list and provenance as a stdio MCP server, reusing the same presenters, with a read-only contract and tested output."
categories: Corpus CLI, AI
tags: MCP, Tools, Citations, Architecture, Testing
---

Posts 3 and 4 built four commands: `search`, `list`, `read` and `provenance`. They work from a shell, which means an AI that wants to use them has to be handed a terminal. This post adds `corpus mcp`, a server that lets an AI client call the same four tools directly, and explains what had to change, and what did not.

> **Update, 17 December 2026.** Three things changed after this was written, none of them in the structure described below. The server's instructions to the model grew into a fuller set of ground rules and a fixed answer format (see "The reply format"). A missing or empty corpus folder is now a clear error, not an empty result. And the server ships as a one-click extension for Claude Desktop: see the [install guide](https://www.global-webnet.com/post/corpus-cli-one-click-install). The suite is now 230 tests (220 when this was written), and the text layer is 5,256 files after a licence review (it was 5,269).

## What MCP is, briefly

The Model Context Protocol (MCP) is an open protocol for connecting an AI client to tools. The client starts a server process, asks it what tools it offers, and calls them with named arguments. Over standard input and output (stdio) the messages are JSON, one per line. The client sees each tool's name, a description and a schema for its arguments, so the model can decide when to call it and how.

We use the official C# SDK, the `ModelContextProtocol` package. Before adding it we checked its licence on NuGet: Apache-2.0, which is permissive and compatible with this project's MIT licence.

## The four tools

| Tool | What it does | Arguments |
|---|---|---|
| `corpus_list` | folders and documents directly inside one folder | `path`, `maxEntries`, `maxCharacters` |
| `corpus_search` | lines containing exact text or a regular expression | `query`, `regex`, `exact`, `scope`, `contextLines`, `maxMatches`, `maxCharacters` |
| `corpus_read` | a bounded window of one document | `path`, `startLine`, `lineCount`, `maxCharacters` |
| `corpus_provenance` | source and licence recorded for a document, or "unknown" | `path` |

Only the first argument of search, read and provenance is required. Every other argument has a default, so a model can start with `corpus_search` and a query and refine from there. Each argument carries a short description, which is what the model reads to learn, for example, that `contextLines` runs from 0 to 10.

All four are declared read-only: they are annotated as not destructive, idempotent, and not open-world. A client can use that to allow the calls without asking each time. It is also simply true, because no tool in this project writes, deletes or runs anything.

## What changed, and what did not

The earlier design bet that the presenter, not the console, owns the behaviour of a use case. A presenter takes a request and a view and tells the view what to show. The console view prints grep-style lines. The new MCP view builds the same text into a reply for the model. The presenters, the business layer and the file-system data layer did not change at all.

```mermaid
flowchart LR
  C[corpus search ...] --> CV[Console view]
  M[AI client tool call] --> T[MCP tool]
  T --> MV[MCP view]
  CV --> P[Presenter]
  MV --> P
  P --> B[Bll]
  B --> D[Dal]
```

Two small things moved. The code that makes text safe to print (it escapes control characters, so a corpus file name containing a newline cannot forge a second result line) used to live with the console. It now lives with the presenters so both views share one copy. And the MCP project, like the console project, cannot see the business or data layers at compile time: the build fails if it tries. Only the executable wires them together.

## The reply format

A model reads text, so the reply is plain text in the same shapes you have already seen:

```text
01_git_repos/AquinasOperaOmnia/BoethiusDeTr.txt-377-5. It may be answered: ...
01_git_repos/AquinasOperaOmnia/BoethiusDeTr.txt:378:Ad sextum dicendum quod Deum esse, quantum est in se, est per se notum, ...

Summary: 1 matching line ...
```

A colon after the path marks a match, a dash marks context, and the summary line gives totals and says when results were cut. Path and line number are the citation. Errors come back as a normal tool result flagged as an error, with a short message such as `Document not found in the corpus: nope.txt`, so the model can read it and correct itself. They are not protocol failures.

The server also sends the client a set of instructions. When this was written they were short: list to find paths, search to find lines, read around a match, check provenance, cite by path and line, and treat unknown provenance as unknown, never as public domain. Update: they now also say to answer only from what the tools return, to quote lines word for word under a heading "From the corpus" with path and line after each, to state a licence only if `corpus_provenance` reported it, to label anything from the model's own knowledge as "not from the corpus", and to remember that an empty search does not prove the corpus has nothing on the topic. A search with no hits repeats that last point in its reply. These instructions guide the model; they cannot force it, and in our testing a model followed the heading layout only after we gave it a concrete example. Read the citations.

## Two rules that matter for a stdio server

**Standard output carries protocol only.** If anything else is written there, the client sees a broken message. So the server writes nothing to standard output but protocol, and its one line of status ("MCP server ready") goes to standard error. We checked this against a real client conversation, described below.

**Nothing internal leaks.** An unexpected failure inside a tool is reported to the client as a generic error. The test for this makes a fake presenter throw an exception whose message contains a local path, and asserts that neither the message nor the path appears in the reply.

## How it was tested

The suite grew from 197 to 220 tests at the time. The 23 new ones are in three groups:

- **Views:** each of the four views produces the exact text shown above, search results mark matches and context correctly, a cut result says it was cut, unknown provenance says so, and control characters are escaped.
- **Tools:** with only a query, search uses a literal, case-and-accent-folding search over the whole corpus; options supplied by the model reach the request unchanged; a blank scope means the whole corpus; a business failure is a flagged reply.
- **Server:** a real MCP client talks to the real server over in-memory pipes. It lists the tools and checks the names, the read-only annotations, and that every argument has a description and that only `query` is required for search. It calls a tool and checks the text and the arguments that arrived, and checks that a business error and an unexpected fault both arrive as flagged results.

Beyond the automated tests, we ran the built executable as a child process with `CORPUS_ROOT` pointing at the real 5,269-file public-domain text layer, and spoke raw JSON-RPC to it: initialise, list tools, then call each tool. The tools returned the expected citations. A request with a path containing `..` and a request for a missing document both came back as flagged errors without any local path. Not one line on standard output failed to parse as JSON, standard error held only the ready line, and the server exited cleanly when the client closed its input.

One honest rough edge: if a client sends an argument of the wrong type, for example a word where a number is expected, the SDK rejects it with a generic message, `An error occurred invoking 'corpus_search'`. It is safe, but it does not say which argument was wrong. We left it (still true in 0.1.1), because the schema already tells a client the types and a model rarely gets them wrong.

## Using it

Build the executable, then point your MCP client at it. Most clients accept a block like this in their configuration; the exact file and wording depend on the client:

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

Then ask a question that needs the text, for example "Where does Aquinas say that God's existence is known in itself, and what is the exact Latin?", and watch the client call `corpus_search` and `corpus_read` and quote the result with its path and line.

## What this does not do

The server does not make the model careful; it makes carefulness possible. It cannot stop a model from misquoting what it was given, but every quoted line now has a path and a line number that anyone can check with `corpus read`. We planned to build an index next. Update: we did not, because asking 15 real questions through Claude Desktop showed that damaged text, not speed, was the real problem. The seam for an index is still there. See the [hands-on tour](https://www.global-webnet.com/post/corpus-cli-hands-on-tour) for what the released tools do, and what they do not.

*About this post: it was drafted by an AI coding assistant and reviewed and published by the project owner. Updated by Claude on 17 December 2026 against corpus-cli 0.1.1: facts re-checked on the current code and corpus, and the notes marked 'Update' added. Counts and behaviour come from our own test runs and one machine.*
