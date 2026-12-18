---
title: "What corpus-cli can do today: a hands-on tour, with the tests we ran"
slug: corpus-cli-hands-on-tour
description: "Every capability of corpus-cli 0.1.1 shown with real commands and real output from a 5,256-file corpus, including what it does not do yet."
categories: Corpus CLI, AI
tags: MCP, Search, Citations, Testing, Tutorial
---

> Drafted by Claude (an AI coding assistant) from a hands-on session on 17 December 2026, then re-run against the released version 0.1.1 the same day. Every command shown was run; output is copied from the terminal, shortened with `...` where lines are long. Timings are from a Windows 11 virtual machine reading a mapped drive, so yours will differ.

Just want to use it with Claude Desktop, without a terminal? Read the [one-click install guide](https://www.global-webnet.com/post/corpus-cli-one-click-install) instead. This post is for people who want to see what is under it.

The earlier posts explain how corpus-cli is built. This one answers a simpler question: **what can I do with it, right now?** It is written to be followed at a keyboard.

## The one-minute version

You have a folder of plain-text books. corpus-cli lets you, or an AI, do four things to it:

| You want to | Command | MCP tool |
|---|---|---|
| See what is in there | `list` | `corpus_list` |
| Find where something is said | `search` | `corpus_search` |
| Read the passage itself | `read` | `corpus_read` |
| Ask where a document came from | `provenance` | `corpus_provenance` |

That is the whole product today. It never writes to the corpus, it has no AI inside it, and it does no ranking. It finds lines and tells you exactly where they are.

```mermaid
flowchart LR
  L[list: what is here?] --> S[search: where is it said?]
  S --> R[read: what does it say, in context?]
  R --> P[provenance: may I rely on the source?]
  R -->|not quite it| S
  P --> A[an answer with path:line citations]
```

## Setup

You need the .NET 10 SDK and Git. PowerShell:

```powershell
git clone https://github.com/BillKrat/corpus-cli.git
cd corpus-cli
$env:CORPUS_ROOT = 'C:\path\to\text'
dotnet build CorpusCli.slnx -c Release
function corpus { dotnet .\src\CorpusCli.Host\bin\Release\net10.0\corpus.dll @args }
```

The last line is a convenience so the examples can say `corpus`. It lasts until you close the terminal.

The corpus used here is the public-domain English text layer: 5,256 files, about 2 GB, on a mapped drive from a Windows 11 virtual machine.

## 1. list: look around

```powershell
corpus list
```

```text
01_git_repos/
03_gutenberg/
04_direct_downloads/
05_ccel/
06_catholic_encyclopedia/
...
16_patrologia_graeca/
14 entries in the corpus root.
```

Give it a folder to go deeper. Folders come first, then documents with their size in bytes, and a big folder is capped rather than dumped:

```powershell
corpus list 01_git_repos/AquinasOperaOmnia -m 12
```

```text
01_git_repos/AquinasOperaOmnia/Ethics1/
01_git_repos/AquinasOperaOmnia/PsalmsAquinas/
01_git_repos/AquinasOperaOmnia/english/
01_git_repos/AquinasOperaOmnia/summa/
01_git_repos/AquinasOperaOmnia/AdoroTe.txt    2341
01_git_repos/AquinasOperaOmnia/AveMaria.txt   24433
...
238 entries in 01_git_repos/AquinasOperaOmnia. Showing the first 12; raise --max or list a deeper folder.
```

## 2. search: find where it is said

### A word, across everything

```powershell
corpus search "transubstantiation" -C 0 -m 5
```

```text
01_git_repos/AquinasOperaOmnia/QDdePotentia6.txt:274:A miracle is described as seldom occurring because it is
contrary to the usual course of nature, even were it to be repeated day after day. Thus the transubstantiation
of bread into Christ’s body occurs every day, yet it ceases not to be miraculous ...
...
394 matching lines in 92 files; 5,256 files scanned in 6.84 s. Showing the first 5; narrow the query or scope to see the rest.
```

Three things to notice:

- Every hit starts with `path:line:`. That is the citation.
- The total (394 lines in 92 files) is complete even though only 5 are shown. You always know how much you are not seeing.
- It read all 5,256 files, with no index, in about seven seconds (6.8 to 7.5 s over several runs).

`-C` is how many lines of context to show around each hit, `-m` is how many hits.

### Inside one collection

`--scope` limits the search to a folder or a file, and is much faster:

```powershell
corpus search "thou art Peter" -C 1 -m 3 --scope 11_catholic_bible
```

```text
6 matching lines in 2 files; 11 files scanned in 0.21 s.
```

### Latin, without worrying about spelling

By default case, accents and ligatures are ignored, so these two find exactly the same 3,234 lines in 670 files:

```powershell
corpus search "caelum"
```

```powershell
corpus search "cælum"
```

Add `--exact` when the spelling is the point. Only the editions that print the ligature come back (549 lines in 111 files):

```powershell
corpus search "cælum" --exact -m 3
```

```text
01_git_repos/ebible/corpus/lat-latVUC.txt:1:In principio creavit Deus cælum et terram.
```

### A pattern

`--regex` takes a regular expression:

```powershell
corpus search "immaculate (conception|heart)" --regex -C 0 -m 4 --scope 06_catholic_encyclopedia
```

```text
241 matching lines in 15 files; 15 files scanned in 0.4 s.
```

## 3. read: see the passage

A search hit is one line. `read` opens the document around it. Take the line number from the hit and start a little above it:

```powershell
corpus read 01_git_repos/AquinasOperaOmnia/QDdePotentia6.txt -n 270 -l 8
```

```text
...:273:Reply to the Second Objection.
...:274:A miracle is described as seldom occurring because it is contrary to the usual course of nature,
even were it to be repeated day after day. Thus the transubstantiation of bread into Christ’s body occurs
every day, yet it ceases not to be miraculous: because the things that happen generally in the whole order
of the universe are to be described as usual occurrences rather than what happens in one individual thing alone.
```

Line 273 tells you something the search hit did not: this is Aquinas's reply to an objection. Reading around a hit is how you avoid quoting an objection as if it were the author's view, which in scholastic texts is an easy mistake to make.

One call returns at most 500 lines, and says which line to continue from.

## 4. provenance: where did this come from?

```powershell
corpus provenance 01_git_repos/AquinasOperaOmnia/QDdePotentia6.txt
```

```text
Document: 01_git_repos/AquinasOperaOmnia/QDdePotentia6.txt
Source and licence: unknown (the corpus records none for this document).
```

It reports a source and licence only if a `_source.json` or `name.source.json` file states one. This text layer currently contains none of those files, so **the answer is "unknown" for every document here**. That is deliberate: the tool will not infer a licence from a folder name.

It does work when the record is there. The Douay-Rheims starter pack from the [install guide](https://www.global-webnet.com/post/corpus-cli-one-click-install) puts a `.source.json` beside each text, and for those the same command prints the source and the licence it records.

## 5. mcp: hand the same four tools to an AI

`corpus mcp` starts a server that speaks the Model Context Protocol on standard input and output. You do not run it by hand; your AI client starts it. Most clients take a block like this:

```json
{
  "mcpServers": {
    "corpus": {
      "command": "dotnet",
      "args": ["C:/path/to/corpus-cli/src/CorpusCli.Host/bin/Release/net10.0/corpus.dll", "mcp"],
      "env": { "CORPUS_ROOT": "C:/path/to/text" }
    }
  }
}
```

If you use Claude Desktop, the one-click extension in the [install guide](https://www.global-webnet.com/post/corpus-cli-one-click-install) does this for you. From there you ask in ordinary language, and the model decides what to search for, reads what it finds, and cites it. On the wire, the calls look like the commands above. These were sent to the real server during testing:

| Call | Result |
|---|---|
| `corpus_list` `{"path": "13_mystics"}` | the 8 folders: Alphonsus, Brother Lawrence, Catherine of Siena, ... Thérèse |
| `corpus_search` `{"query": "transubstantiation", "scope": "01_git_repos/AquinasOperaOmnia"}` | cited hits in 1.2 s |
| `corpus_read` `{"path": "...QDdePotentia6.txt", "startLine": 273, "lineCount": 2}` | the two lines, then `Continue with startLine 275` |
| `corpus_provenance` `{"path": "...QDdePotentia6.txt"}` | `unknown ... Do not assume it is public domain.` |

The server also hands the model a short set of ground rules when it connects: answer only from what the tools return, cite path and line for every quotation, state a licence only if `corpus_provenance` reported it, and label anything from the model's own knowledge as not from the corpus. An empty search carries a reminder that no hits does not mean the corpus has nothing on the topic. These guide the model; they cannot force it, so read the citations.
## How it was tested

Two different ways, and they answer different questions.

### Automated: does the code do what we designed?

```powershell
dotnet test CorpusCli.slnx
```

230 tests, all passing, in about ten seconds. They use small temporary folders, so you do not need the corpus to run them.

| Test project | Tests | An example of what it proves |
|---|---|---|
| Bll | 60 | limits are enforced: asking for 999 matches is refused |
| Cli | 57 | arguments parse, and failures map to the right exit code |
| Dal.FileSystem | 57 | accent and ligature folding; paths cannot escape the corpus folder |
| Mcp | 28 | the four tools reply with cited, bounded text and safe errors |
| Presenters | 19 | each use case turns results and failures into the right view |
| Architecture | 9 | the layering itself: a forbidden project reference fails the build |

### By hand: does it behave on the real corpus?

Unit tests cannot tell you that, so we also tried to use it, and tried to misuse it:

| We tried | What happened |
|---|---|
| `corpus read ..\..\Windows\win.ini` | refused: the path must be inside the corpus (exit 2) |
| `corpus read no/such/file.txt` | `Document not found in the corpus` (exit 3) |
| `corpus search "(unclosed" --regex` | `not a valid regular expression ... Not enough )'s` (exit 2) |
| `corpus search "grace" -m 999` | `MaxMatches must be between 1 and 200` (exit 2) |
| `corpus search "xyzzyplugh" --scope 11_catholic_bible` | `0 matching lines in 0 files; 11 files scanned` (exit 0: no hits is an answer, not an error) |
| `corpus_read` over MCP with `"path": "../secrets.txt"` | the same refusal, returned to the model as a tool error |
| `corpus_search` over MCP with `"maxMatches": 999` | the same limit, returned as a tool error |
| a corpus folder that does not exist, or one that starts with `~` | an error saying the folder is not set or cannot be found, and to choose it with Browse or give the full path |
| a corpus folder that holds only `.md` files | an error saying it has no `.txt` files, instead of a silent "0 matches" |

## What it does not do, and where it will surprise you

This is the part worth reading twice. All six showed up in real use.

**1. It does not understand questions.** `corpus search "how do I deal with grief"` returns 0 hits, because no line contains those words in that order. Turning a question into good searches is the AI client's job. From the command line, you are the one who does it.

**2. It matches one line at a time.** A phrase that wraps onto the next line will not be found. Search for a short, distinctive part of the phrase, then `read` around it.

**3. A correct citation can point at garbled text.** One Douay-Rheims New Testament file in this corpus was extracted from a two-column page, and the columns are interleaved. Line 1139 of that file reads:

```text
thou art Peter; and upon this rock I will follow me. 25. For he that will save his
```

That is half of Matthew 16:18 glued to half of 16:25. The tool reported it faithfully, with an exact path and line, and it is not what the verse says. A clean copy of the same translation is elsewhere in the corpus:

```powershell
corpus read 01_git_repos/ebible/corpus/eng-engDRA.txt -n 23759 -l 1
```

```text
01_git_repos/ebible/corpus/eng-engDRA.txt:23759:And I say to thee: That thou art Peter; and upon this rock I will build my church, and the gates of hell shall not prevail against it.
```

A citation proves where the words came from. It does not prove the file is a good copy. Scanned books also carry ordinary OCR errors, and some files contain the replacement character where a quotation mark used to be.

**4. The same work can appear more than once.** For example, the Catena on Matthew is present both as `AquinasOperaOmnia/CAMatthew.txt` and as `AquinasOperaOmnia/english/CAMatthew.txt`. A hit count is a count of lines, not of independent witnesses.

**5. A wrongly typed MCP argument gets an unhelpful error.** Sending `"lineCount": "lots"` returns only `An error occurred invoking 'corpus_read'.` It is safe, but it does not tell the model what to fix. Still true in 0.1.1.

**6. Only `.txt` files are searched.** Markdown, HTML, PDF and Word files in the same folder are skipped without a word, as long as at least one `.txt` file is there. An entirely empty or non-text folder is reported as an error, as the table above shows, but a mixed one is not.

## Try it yourself in ten minutes

1. `corpus list`, then list one folder that interests you.
2. Search for a word you know is in there, with `-m 5`.
3. Pick a hit and `read` 20 lines starting 10 lines above it.
4. Run the same search with `--scope` and compare the time.
5. Search for a Latin word with and without its ligature.
6. Ask `provenance` about the file you read.
7. Now think of a question you actually want answered, and see how many searches it takes you. That number is roughly the work an AI client will do for you.

## What came next

We did what this post said we would: asked the server 15 real questions through an AI client and wrote down what happened. 13 were answered from the corpus with citations read back against the files, and 2 were correctly not answered. Nothing failed for lack of semantic search or speed. What got in the way was the quality of some of the text: interleaved columns, missing spaces, and website debris in some files, as in item 3 above. So the next work is cleaner text and better source records, not a bigger search engine. An index, semantic search and a hosted version are parked until real use shows they are needed.
