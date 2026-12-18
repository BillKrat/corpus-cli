---
title: "Building search for Latin, Greek and English: rules, tests and real numbers"
slug: building-corpus-search-latin-greek-measurements
description: How corpus-cli matches Latin and Greek text, what its tests cover, and measurements of scanning versus indexing on about 5,300 public-domain files.
categories: Corpus CLI, AI
tags: Search, Latin, Unicode, SQLite, FTS5, Performance
---

Post 2 described the layers. This post covers what is inside the first data layer: how a line of Latin or Greek is compared with a query, how we tested that, and the first honest speed measurements, including a comparison with a full-text index we built as an experiment.

> **Update, 17 December 2026.** The matching rules below are unchanged. Counts have moved: the suite is now 230 tests (it was 88 when this was written), and the text layer is 5,256 files, not 5,269, because we set aside 13 works while reviewing licences. The phrase below now finds 907 lines in 58 files instead of 914 in 59, which is that change, and a whole-corpus scan of it took about 7 seconds on 17 December on the released build. The question at the end, scan or index, was answered by use: see "What we decided".

## What counts as a match

A reader who types `aeterna` expects to find `æterna`, `AETERNA` and `aetérna`. Someone searching Greek expects `λογος` to find `λόγος` and to treat the two forms of sigma as one letter. So the default search ignores case, accents and ligatures. It does this on a copy of each line, and the text we show you is always the original.

The folding rules:

| Source text | Treated as |
|---|---|
| `æ`, `ǽ` | `ae` |
| `œ` | `oe` |
| `ß` | `ss` |
| long s (`ſ`) | `s` |
| final sigma (`ς`) | `σ` |
| accents and other combining marks | removed |
| upper case | lower case |

Two options turn this off. `--exact` compares characters as written. `--regex` treats the query as a regular expression that ignores case but not accents, because folding a pattern is ambiguous: what should `[é]` mean?

The folded line can be shorter or longer than the original (`æ` becomes two letters), so the code keeps a map from each position in the folded line back to the original. That map is what lets the result show the real line, and what lets a very long line (some corpus lines are thousands of characters) be cut around the match without cutting through a letter and its accent.

Most lines in an English or Latin text are plain ASCII. For those, and for an ASCII query, the code takes a fast path with no copying. Only a line with non-ASCII characters pays for the full fold.

## Limits are part of the feature

Search tools used by AI agents must not be able to return the whole corpus. The business layer caps a search at 200 matches and 100,000 characters (defaults of 50 and 20,000), cuts any line at 500 characters around the match, and puts a one-second time limit on each regular-expression match so a pathological pattern cannot hang the tool. Results are sorted by path and then line number, so the same question gets the same answer each time. That sounds minor until you try to debug an agent that gets a different answer from the same call.

## How it was tested

The repository has 88 tests across five projects, and the build treats warnings as errors. The ones that taught us something:

- **Matching:** the same line in four spellings (`æ`, `ae`, `Æ`, accented) all match one query; Greek with accents and final sigma matches the bare form; `--exact` finds only the exact spelling.
- **Edges:** context is clipped at the start and end of a file; a long line with accented text still shows the match after being cut.
- **Totals and order:** six matches in three files with a cap of three returns three hits, reports six, says it was truncated, and lists them in path order; forty files searched twice return identical results.
- **Safety:** a scope of `../outside`, or one that does not exist, is "not found" and does not reveal anything about the outside; a symbolic link inside the corpus is not followed; a missing corpus folder gives a message with no absolute path in it.
- **Exit codes:** each outcome maps to a distinct exit code, so a script can tell a bad query from a missing corpus.

One test failed on its first run. It was the test that was wrong: it expected `eterna` not to match `aeterna`, but of course it is a substring. A matcher that ignores accents should still be a substring matcher, and we removed the case.

Corpus file names also contain newline and tab characters (a handful of them, from an upstream download script that does not clean titles). Windows cannot create such a file, so the test for them runs only on systems that can, and the console view escapes them when printing. The cause is in that script, and we plan to report it to the maintainers.

## The measurements

We measured on the public-domain part of the text layer: 5,269 files at the time, about 2 GB, in a virtual machine reading a shared folder. That is a slow disk path, which makes it a useful stress test but not a typical one. The question was one phrase, `per se notum`, which had 914 matching lines in 59 files then.

| Approach | Time for the phrase |
|---|---|
| Our file-system data layer, debug build | 8.8 to 10 s |
| Our file-system data layer, release build | 6.3 s |
| Reading every file once, with no matching at all | about 12 s (cold, with scripting overhead) |
| Full-text index (SQLite FTS5), phrase query | 15 to 30 ms |

Two lessons. First, a release build is a third faster than a debug build, which is worth knowing before judging any tool. Second, simply reading the files took longer than our whole search, so on this disk path the scan is limited by reading rather than by our matching code. Optimising the matching loop would be effort in the wrong place. (The earlier ripgrep figure of about 1.6 s in post 1 was on a local SSD with a warm cache; the machines are different, so do not compare the two columns directly.)

## What the index costs

To know what the alternative really looks like, we built the index experimentally. Each file was split into passages and loaded into SQLite with the FTS5 full-text module:

- 804,393 passages from the 5,269 files.
- An index of 4.7 GB, about 2.3 times the size of the text itself. A variant that matches any substring was 3.8 times larger again.
- Phrase and AND queries in 9 to 28 ms.
- Ranked queries on very common words took 0.8 to 1.6 s, because ranking has to score a huge number of matches.
- The index did not treat `æ` and `œ` as `ae` and `oe`, so the text has to be normalised first.

So the trade is clear. The index is roughly two hundred times faster on a phrase, but it needs gigabytes of disk, a build step, and its own normalisation, and it gives passages rather than exact line numbers unless you store them. The scan needs nothing and is always correct against the files on disk.

## What we decided

We keep the scan as the default and as the reference for correctness. An index-backed data layer is planned as a second implementation of the same interface, built by a script outside the repository, and verified by running the same queries through both and requiring the same lines back. Until it exists and passes that check, the scan is what we ship.

The unresolved question is which one a person actually wants. If you search a few times a day, a six-second scan is fine. If an agent runs fifty searches in a loop, it is not. We said we would measure that with a real agent before choosing, and we did. Update: we asked 15 real questions through Claude Desktop. 13 were answered from the corpus with citations that we checked against the files, and 2 were correctly not answered. None failed because of speed or because the search was not semantic. What got in the way was damaged text: interleaved columns, missing spaces, website debris in some files. So the scan stays as the default, and an index stays parked until real use shows we need one. For scale, a scan of 82,109 `.txt` files with no index took about 42 seconds.

## Try it

Point the tool at a folder of `.txt` files and search:

```sh
export CORPUS_ROOT=/path/to/text
corpus search "per se notum" --scope 01_git_repos -C 1 -m 5
corpus search "^utrum .* sit$" --regex
corpus search "æterna" --exact
```

The summary line on standard error tells you the total, the files scanned and the time, so you can run your own measurements.

*About this post: it was drafted by an AI coding assistant and reviewed and published by the project owner. Updated by Claude on 17 December 2026 against corpus-cli 0.1.1: facts re-checked on the current code and corpus, and the notes marked 'Update' added. All timings are from our own runs on one machine and are not benchmarks of any other tool.*
