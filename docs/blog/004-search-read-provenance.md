---
title: "Search, read, verify: giving an AI the tools to check its own citations"
slug: search-read-provenance-ai-citations
description: "How corpus-cli adds list, read and provenance so an AI can find a passage, read around it, and state where it came from without guessing a licence."
categories: Corpus CLI, AI
tags: Search, Citations, Provenance, Testing, CLI
---

Post 3 built `search`. Search alone gives an AI a line and a line number, which is enough to say "it is somewhere here" but not enough to quote responsibly. This post adds the other three tools that make a research loop: `list`, `read` and `provenance`, and explains the rules we gave each one.

> **Update, 17 December 2026.** The tools behave as described in version 0.1.1; we re-ran the examples at the end. The suite is now 230 tests (197 when this was written). The text layer is 5,256 files, after we set aside 13 works in a licence review (it was 5,269). One thing is new: the Douay-Rheims starter pack in the [install guide](https://www.global-webnet.com/post/corpus-cli-one-click-install) ships a `.source.json` beside each text, so `provenance` reports a real source and licence for those two files instead of "unknown".

## The loop

```mermaid
flowchart LR
  L[list: what is here?] --> S[search: where is the phrase?]
  S --> R[read: what surrounds it?]
  R --> P[provenance: where did this text come from?]
  P --> A[Answer with a citation and a licence]
  R --> S
```

Each tool does one small thing and returns a bounded result. The AI decides the order. Nothing in the tool ranks or summarises, because that judgement belongs to the caller.

## list: find your way without guessing

`corpus list` with no argument shows the collections at the top of the corpus. `corpus list 05_ccel` shows what is inside one. Folders print with a trailing slash, documents print with their size in bytes, and folders come first. The point is that an AI can discover real paths instead of inventing them, and a made-up path gets a clear "not found" and not a silent empty answer.

A listing has a cap on entries like every other tool, and the summary says how many entries exist in total so a cut list never looks like a complete one.

## read: a window, not a file

`corpus read <path> --start 377 --lines 3` prints lines 377 to 379 of one document, each as `path:line:text`, in the same shape as search results. Three rules matter:

- **The numbers match search.** Search and read use the same line-reading routine, so a line number from one is the line number in the other. We tested that by searching for a phrase, reading the line it reported, and getting the same text back.
- **It is bounded.** A request is limited to 500 lines and a character budget. A very long line is cut and marked, and if the window is cut short the summary says which line to continue from (`--start 5`), so a long document is read in pieces and never in one unasked gulp.
- **Asking past the end is an error.** A document with 2,476 lines asked for line 5,000 returns "the document has 2,476 lines" and not an empty success. An empty success looks like a finding.

## provenance: unknown stays unknown

Some collections come with small JSON files, called sidecars, that record the source, the licence and whether attribution is required. `corpus provenance <path>` finds the nearest one and prints what it states:

```text
Document: 06_catholic_encyclopedia/sub/a.txt
Source: The Catholic Encyclopedia (1913 Edition, 15 Volumes)
URL: https://www.newadvent.org/cathen/
Licence: Public Domain (text content)
Attribution required: no
Language: English
Downloaded: 2026-03-31
Recorded in: 06_catholic_encyclopedia/_source.json
```

The lookup order is the document's own sidecar (`name.source.json`), then a `_source.json` in the same folder, then each parent folder up to the corpus root, so the nearest statement wins. A sidecar that is oversized, not valid JSON, or not an object is skipped in favour of the next one up, and a value of the wrong type is treated as not stated.

The rule that matters most is what happens when there is no sidecar. When we ran it on the public-domain text layer we use, we found no sidecar files in it at all, so most documents there report:

```text
Source and licence: unknown (the corpus records none for this document).
```

It does not say "public domain" because the folder happens to be called that. A research tool that fills in a licence by default will eventually tell someone a copyrighted text is free to reuse. Saying "unknown" costs the user one more question. Guessing wrong costs more.

## Safety rules shared by all three

Every path an input can influence is resolved under the corpus root. A `..`, a drive letter, a leading slash, a control character or a path that is too long is rejected before any file is touched, and again in the business layer, because the second check is what protects a future caller that skips the first. Error messages never contain the local folder the corpus lives in. The sidecar reader refuses to follow a symbolic link, so a sidecar cannot point outside the corpus.

The same exit codes apply everywhere: 0 for success, 2 for a bad request, 3 for not found, 4 for an unreadable corpus. A script, or an AI calling the tool, can tell the difference.

## How it was tested

The suite grew from 88 to 197 tests. The new ones lean on behaviour that is easy to get subtly wrong:

- nearest sidecar wins over a parent; a per-document sidecar wins over a folder one;
- a malformed sidecar falls back to the parent's rather than failing the whole request;
- a missing sidecar produces no fields at all, and the console says "unknown" and never "public domain";
- listing orders folders first, lists only corpus documents, reports the real total when it cuts, and treats a file path or a missing folder as not found without revealing the root;
- the business layer rejects every bad path or limit before the data layer is called (the tests count the calls);
- the console never lets a control character from a file name reach the terminal.

On the real 5,269-file corpus of the time, `corpus list` and `corpus read` behaved as designed, and a `provenance` call on a document with no sidecar returned "unknown". We also checked the positive case with a real sidecar copied from the downloaded corpus into a scratch folder, because the text layer we use has none to test with.

## What this does not do

These tools do not tell you whether a passage is a good answer. They do not rank, summarise or translate. They give an AI exact access, and the means to show its work. That is the whole design of the approach described in post 1, and it is why the tools are small.

The next post adds the stdio server, so an AI client can call these four tools directly rather than through a shell. The same presenters serve it; only the view changes.

## Try it

```sh
export CORPUS_ROOT=/path/to/text
corpus list
corpus list 05_ccel --max 20
corpus search "per se notum" -m 1
corpus read 01_git_repos/AquinasOperaOmnia/BoethiusDeTr.txt -n 377 -l 3
corpus provenance 01_git_repos/AquinasOperaOmnia/BoethiusDeTr.txt
```

*About this post: it was drafted by an AI coding assistant and reviewed and published by the project owner. Updated by Claude on 17 December 2026 against corpus-cli 0.1.1: facts re-checked on the current code and corpus, and the notes marked 'Update' added. Counts and behaviour come from our own test runs and one machine.*
