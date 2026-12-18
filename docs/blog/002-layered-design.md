---
title: "One question, five layers: the design behind corpus-cli"
slug: corpus-cli-layered-design
description: "How corpus-cli keeps search swappable: one coarse request, a business layer, a data layer behind an interface, and presenters that serve any screen."
categories: Corpus CLI, AI
tags: Architecture, Dependency Injection, MVPVM, .NET, Testing
---

Post 1 ended with a promise: the code is layered so that nothing is welded to how files are scanned. This post shows what that means in the code we wrote for the first command, `corpus search`, and how the build itself enforces it.

> **Update, 17 December 2026.** The design below is unchanged in the released version 0.1.1. The "later" items are done: the MCP project exists (post 5), and the suite is now 230 tests in six test projects. The index mentioned near the end has not been built, because a trial of 15 real questions did not show that speed was the problem.

## The goal in one sentence

A request such as "find this phrase in this collection" should mean the same thing whether it comes from a person at a terminal or an AI agent over MCP, and whether it is answered by scanning files or by querying an index. Everything else follows from that.

## The five layers

```mermaid
flowchart TD
  H[Host: composition root] --> CLI[Cli: console view and commands]
  H --> MCP[Mcp: tool declarations and result view]
  CLI --> P[Presenters: view models and view interfaces]
  MCP --> P
  P --> B[Bll: validation and budgets]
  B --> D[Dal: file system, later an index]
  P --> C[Core: messages, entities, contracts]
  B --> C
  D --> C
```

| Project | Responsibility | May reference |
|---|---|---|
| Core | records, exceptions, `ICorpusBll`, `ICorpusDal` | nothing at all |
| Bll | rules and limits; fits a result into a budget | Core |
| Dal.FileSystem | reads files, matches lines, guards the root folder | Core |
| Presenters | turns a response into view models; catches expected failures | Core |
| Cli | prints a view model; maps outcomes to exit codes | Core, Presenters |
| Mcp | declares the four tools and turns a view model into a reply for a model | Core, Presenters |
| Host | the only project that sees everything; wires it up | all |

The unusual part is what is missing: the Cli cannot reference the business layer or the data layer, and nothing but the Host can reference a data layer. That is not a convention. It is a test.

## One coarse message

The contract between layers is two records and two interfaces. This is the whole data-layer seam:

```csharp
public interface ICorpusDal
{
    Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken);
}
```

`SearchRequest` carries the query, whether it is literal text or a regular expression, how forgiving the match is, an optional corpus-relative scope, the context lines wanted, and two limits. `SearchResponse` carries the hits, the total number of matches, and a flag saying whether the hits were cut. Each hit holds a citation: path, first line and last line.

Two choices matter here.

- **The message is the same all the way down.** The data layer receives the request the presenter built. There is no second translation to keep in sync, and a future index-backed data layer implements exactly the same method.
- **The total is always complete.** A search for a common word returns the first fifty lines but still reports that there are 9,000. An agent that is told the result was truncated can narrow the question. An agent that is silently shown fifty lines of 9,000 draws conclusions from a sample.

## Who owns which rule

The business layer owns the rules that protect the tool: a query must not be empty or longer than 1,000 characters, a regular expression must compile, context is 0 to 10 lines, a search returns at most 200 matches and 100,000 characters, and a scope may not contain `..`, a drive letter or a leading slash. It also trims a result to the character budget, always keeping the first hit so a small budget never turns a real match into an empty answer.

The data layer owns everything about files: which extensions count as corpus text, how a path is resolved, and what to do with symbolic links (they are not followed, so a link cannot lead a search outside the corpus folder). It never reports an absolute path in a message, so a failure shown to a user does not reveal where the corpus lives on their machine.

The split is deliberate. If the data layer were also the validator, a second implementation would have to repeat every rule and might drift. With the rules in one place, a new data layer inherits them.

## Presenters and views

The presenter has one job: call the business layer, and turn the response or the failure into something a screen can show.

```csharp
public interface ISearchView
{
    void ShowResult(SearchViewModel result);
    void ShowError(ErrorViewModel error);
}
```

The view is passed to the presenter on each call rather than injected. One presenter instance can therefore serve the console and the MCP server, each with its own view, with no registration conflict. View models are plain records of numbers and strings, so a view needs no knowledge of the rest of the system.

Expected failures (bad request, scope not found, corpus not readable) become an outcome and a plain message. Anything unexpected is not caught by the presenter; it travels to the host, which has a single handler that prints a short message and returns a distinct exit code. No stack trace ever reaches a user.

The console view prints results the way `grep -n` does, `path:line:text`, with `--` between hits, so everything a person already knows about grep carries over. Results go to standard output and the summary goes to standard error, so a pipe receives only data. Corpus file names and lines are passed through an escape step first: a few corpus file names contain newline and tab characters, and a line could contain terminal escape sequences, and neither should be able to rewrite the screen.

## Wiring without magic

Each layer exposes one explicit registration method, and the host calls them in order:

```csharp
services.AddCorpusBll();
services.AddFileSystemCorpusDal(options => options.RootPath = root);
services.AddCorpusPresenters();
services.AddCorpusCli();
```

There is no assembly scanning. To use a different data layer, you change one line in the host. Every extension class has a distinct name on purpose: the project rule is that a type name appears once across all namespaces, which keeps both human searches and AI-assisted searches unambiguous.

## Rules as tests

The architecture tests read the project files and fail the build when:

- a reference appears that is not on the allowed list;
- Core gains a package or a project reference;
- a presentation project references a business or data layer;
- a source file sits at a project root;
- a project is missing from the solution.

When a rule is broken, the fix is to change the code or to record an exception with a reason. Quietly loosening a test is not an option. This matters more when an AI assistant writes much of the code: a rule that lives only in a document gets forgotten; a rule that lives in the build does not.

Warnings are also treated as errors. In this milestone that caught an un-awaited asynchronous assertion in a test, which would otherwise have passed while checking nothing.

## What this buys, and what it costs

The benefit is concrete. The first data layer scans files. The measurements in the next post show that an index would answer a phrase in tens of milliseconds instead of seconds, but would cost gigabytes of disk. Because the seam exists, that is a decision we can make later by adding a second implementation and changing one registration, and we can check it by running the same queries through both and comparing answers. (Update: we have not needed to. See post 3.)

The cost is also concrete: more projects and more files than a single console program would need. For a tool this size that is a real price. We accept it because the same code will be reached from a terminal, an agent and perhaps other hosts, and because the layers make each piece small enough to test on its own.

Post 3 covers the first real measurements and the matching rules for Latin and Greek.

*About this post: it was drafted by an AI coding assistant and reviewed and published by the project owner. Updated by Claude on 17 December 2026 against corpus-cli 0.1.1: facts re-checked on the current code and corpus, and the notes marked 'Update' added. The code samples are abridged from the repository.*
