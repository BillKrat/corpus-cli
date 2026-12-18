---
title: "Retrieval for AI research: RAG, DCI, and what we are building"
slug: rag-dci-what-we-are-building
description: "Why corpus-cli starts with Direct Corpus Interaction instead of a RAG index: how RAG works, what DCI changes, and what we measured on the corpus."
categories: Corpus CLI, AI
tags: DCI, RAG, Retrieval, MCP, Architecture
---

We are building `corpus-cli`, a small command-line tool and local MCP server that lets you point your own AI at a large collection of Catholic texts and research it with exact, citable evidence. This first post builds the shared vocabulary: what RAG is, what Direct Corpus Interaction (DCI) changes, and why we are starting with DCI.

> **Update, 17 December 2026.** This post was written first, before any code. The bet it describes held: version 0.1.1 is released, it scans the files directly with no index, and a trial of 15 real questions found that what limited us was the quality of some of the text, not search speed. A scan of 82,109 `.txt` files, with no index, took about 42 seconds. If you want to use it, read the [one-click install guide](https://www.global-webnet.com/post/corpus-cli-one-click-install); to see what it does, read the [hands-on tour](https://www.global-webnet.com/post/corpus-cli-hands-on-tour). Notes below mark what has changed.

If you have never built a retrieval system, read on from the top. If you already have, jump to the section titled Direct Corpus Interaction (DCI).

## The problem

A language model can only read what fits in its context window. A research corpus is far larger. The first set we measured was 47,414 plain-text files, 5.7 GB, with works as large as the Patrologia volumes. (Update: the public-domain English text layer we used from the next post onward is smaller, 5,256 files and about 2 GB. We did not find a record explaining the difference in the first figure, so treat it as the size of the larger download we started with.) Something has to decide which few thousand words the model sees for each question. That "something" is retrieval, and the way you design it shapes what the model can ever find.

## RAG in five steps

Retrieval-Augmented Generation (RAG) is the standard answer. A typical pipeline:

1. **Chunk** each document into passages.
2. **Index** the chunks, either by words (sparse, e.g. BM25) or by meaning (dense: an embedding model turns each chunk into a vector).
3. **Retrieve** the top-k chunks most similar to the question.
4. **Hand** those k chunks to the model.
5. **Generate** the answer from them.

Sparse retrieval behaves like an exact-lookup system: great when the precise words matter (a name, a quotation, a Latin phrase). Dense retrieval behaves like a concept lookup: great when the question and the text use different words for the same idea. Both are mature, fast, and widely used.

```mermaid
flowchart LR
  Q[Question] --> R[Retriever: index and top-k]
  R --> K[k chunks]
  K --> M[Model reasons]
  M --> A[Answer]
```

The model reasons only over what comes out of the retriever box.

## Where the top-k step hurts

The model only ever sees what the retriever returns. In the words of the DCI paper's abstract, the fixed similarity interface "compresses access into a single top-k retrieval step before reasoning," and "evidence filtered out early cannot be recovered by stronger downstream reasoning."

Research questions often need things a single similarity query is bad at:

- **Exact lexical constraints:** this phrase, spelled this way.
- **Sparse clue conjunctions:** several weak clues that only identify the passage together.
- **Local context checks:** looking at the lines around a match to see whether it is a definition, an objection, or a quotation of someone else.
- **Multi-step hypothesis refinement:** search, read, revise the guess, search again.

A human researcher does exactly this: search, skim, narrow, check the neighbouring lines, follow a reference. A fixed top-k interface hides that whole loop from the model.

## Direct Corpus Interaction (DCI)

Li et al. (2026), *Beyond Semantic Similarity: Rethinking Retrieval for Agentic Search via Direct Corpus Interaction* ([arXiv 2605.05242](https://arxiv.org/abs/2605.05242)), study a different interface. Instead of a retriever, the agent works on the raw corpus with general-purpose terminal tools: `grep`, file reads, shell commands, small scripts. There is no embedding model, no vector index, no retrieval API, and no offline indexing step.

*A note on the name: in this project DCI always means Direct Corpus Interaction. It is unrelated to the "Data, Context, Interaction" software pattern.*

The shape of the interaction changes from one pass to a loop:

```mermaid
flowchart LR
  Q[Question] --> M[Model plans a step]
  M --> T[Tool: list, search or read]
  T --> C[(Corpus files)]
  C --> O[Bounded result with citation]
  O --> M
  M --> A[Answer with citations]
```

What the paper reports (their benchmarks, their agents; we have not reproduced these):

- On BrowseComp-Plus with the same Claude Sonnet 4.6 backbone, swapping an embedding retriever for DCI raised accuracy from 69.0% to 80.0% and cut the estimated cost over the evaluation set from 1,440 USD to 1,016 USD.
- On six multi-hop QA benchmarks, DCI with Claude Code averaged 83.0 against 52.3 for the strongest retrieval-agent baseline.
- A deliberately restricted agent with only `read` and `grep` still beat the embedding-retriever agent in one ablation (61% vs 45% on a 100-question subset), and unrestricted bash added about 12 points more at a much higher tool-call cost.

The paper's explanation is **retrieval interface resolution**: DCI wins less by surfacing more of the right documents than by letting the agent operate on units smaller than a document. Once it reaches a useful file, it can probe, read the surrounding lines, and verify. In their trajectory analysis the DCI agent covered fewer of the gold documents on average (28.0 vs 56.7) but localized the evidence far more precisely (48.4 vs 21.7).

## The honest limits

The same paper is clear about where DCI is weak:

- **Breadth.** When they grew the corpus from 100K to 200K documents, accuracy fell by 13.6 points and tool calls per question went from 38.5 to 86.9. At 400K documents accuracy fell to 37.5%. Finding the first useful anchor gets expensive as the haystack grows. Dense and sparse indexes remain the scalable choice for large static corpora.
- **Agent strength.** A weaker model searches too broadly or fails to recover from dead ends.
- **Context pressure.** Raw tool output piles up. The authors cap each tool result (their settings range from 20,000 to 50,000 characters) and compact old results.

## Why DCI fits this project, and how we will check

Our users download the whole corpus to their own machine and bring their own AI. That is the DCI setting: a local, unchanging collection and an agent that can run tools. DCI also needs no indexing step, so there is nothing for a user to build or keep in sync.

But "fits" is a hypothesis, not a result. The deciding question is whether an exact scan of the corpus is fast enough. We ran a first measurement on that larger set (47,414 files, 5.7 GB, a laptop SSD, file cache warm):

| Scan | Time |
|---|---|
| `ripgrep`, case-insensitive count of one phrase across every file | about 1.6 s |
| BSD `grep -r`, same question, listing matching files | about 78 s |

Same data, same question, 50 times apart. That is the first real lesson for the code: **how we scan matters more than whether we scan.** A naive single-threaded scan could make DCI feel broken; a fast, parallel one makes it feel instant. (Warm cache flatters both numbers.) Update: we did not repeat these two runs. Instead, post 3 measures our own scanner on the 5,256-file layer: about seven seconds for a whole-corpus phrase over a network share, and under a second inside one collection.

## What a DCI session looks like

Here is an *illustrative* session, not a recorded run. The user asks: "Where does Aquinas ask whether God's existence is self-evident?" An agent with grep-style tools might:

1. `search "utrum Deum esse sit per se notum"` across the corpus. Real matches exist in several collections: `01_git_repos/AquinasOperaOmnia/QDdeVer10.txt` line 1115 (*De veritate*), `01_git_repos/AquinasOperaOmnia/summa/FP/FP002.txt` line 30 (the Summa's own list of articles) and `15_late_scholastics/cajetan/cajetan_opera_omnia.txt` lines 2474 to 2478 (Cajetan, introducing the same question). We re-ran this search on 17 December and these lines are still there.
2. `read` the 40 lines around each match to see which is the question itself and which is commentary.
3. `search` for a second clue to confirm the Summa passage, then answer with citations: path and line numbers for every quoted line.

Notice what the tool did not do: rank the results, summarize them, or decide what is relevant. The model did the thinking; the tool provided access.

## What we are building

`corpus-cli` gives the agent a handful of small, exact, read-only tools:

| Tool | Purpose |
|---|---|
| `list` | collections and documents (the `find`/`ls` of the corpus) |
| `search` | exact text or regex over a scope, with context lines, line numbers and counts |
| `read` | a bounded range of lines from one document |
| `provenance` | where a document came from and under what licence, when known |

Rules every tool follows: results are size-capped and say when they were truncated; every result carries a citation; nothing writes anywhere.

Underneath, the code is layered so that none of the above is welded to how files are scanned. A Presenter calls a business layer through an interface, and only the business layer knows about the data layer, also behind an interface. Today the data layer scans files. If measurement ever shows scans are too slow on some machine, we can add a second data layer backed by an index (SQLite FTS5, for example) and switch to it by changing one registration, with no change to the tools. We are not building that index now, and the paper gives us a reason not to assume we need it. Post 2 will cover the layering in detail.

## Try it yourself

You do not need our tool to feel DCI. With the corpus on your disk and [ripgrep](https://github.com/BurntSushi/ripgrep) installed:

```sh
rg -n -i "per se notum" /path/to/corpus | head -20      # find
rg -n -i "per se notum" /path/to/corpus -g '*Aquinas*'  # narrow to a scope
sed -n '2465,2490p' cajetan_opera_omnia.txt   # read local context, run from the file's folder
```

Those three moves, find, narrow, read in context, are the whole idea. A language model can make them thousands of times faster than we can, as long as the interface lets it.

Latin spelling will bite you quickly (`ae` against `æ`, accents, `u`/`v`). That is a real design question for the tool, and it is where the next posts go.

## Next

- Post 2: the layered design (Presenter, Bll, Dal) and why it makes the scanner swappable.
- Post 3: building `search` test-first, and what we learn from the real corpus.
- Posts 4 and 5: `list`, `read` and `provenance`, then the MCP server.
- Then the [hands-on tour](https://www.global-webnet.com/post/corpus-cli-hands-on-tour) and the install guides ([developers](https://www.global-webnet.com/post/corpus-cli-ask-a-question-in-ten-minutes), [everyone else](https://www.global-webnet.com/post/corpus-cli-one-click-install)).

*Source: Zhuofeng Li et al., "Beyond Semantic Similarity: Rethinking Retrieval for Agentic Search via Direct Corpus Interaction," arXiv:2605.05242, 2026.*

*About this post: drafted by an AI coding assistant (GitHub Copilot) at the direction of the project owner, who reviews and publishes it. Updated by Claude on 17 December 2026 against corpus-cli 0.1.1: facts re-checked on the current code and corpus, and the notes marked 'Update' added. Numbers from the paper are cited; numbers about our corpus are things we measured on the extracted text layer, and the post says how.*
