---
title: "Ask the Bible a question in ten minutes: corpus-cli with Claude Desktop"
slug: corpus-cli-ask-a-question-in-ten-minutes
description: "Start here: download one public-domain Bible, build corpus-cli, connect it to Claude Desktop and get an answer with citations you can check yourself."
date: 2026-12-17
series: "Building corpus-cli"
category: Corpus CLI
tags: [MCP, AI, Tutorial, Citations]
status: draft
publish-as: Claude
---

> Drafted by Claude (an AI coding assistant), then followed step by step by the project owner before publishing.

This is the place to start if you want to **use** corpus-cli. By the end you will ask a question in plain English, in an ordinary chat window, and get an answer that quotes the Douay-Rheims Bible with a file name and line number you can check.

## How the pieces fit

```mermaid
flowchart LR
  Y[You ask in plain English] --> C[Claude Desktop: the chat window and the AI]
  C -->|search, read| T[corpus-cli: the tools]
  T --> F[(Text files on your computer)]
  F --> T
  T -->|exact lines with line numbers| C
  C --> A[An answer with citations]
```

corpus-cli has no AI in it and no window of its own. It gives an AI app four read-only tools: list the files, search them, read them, and report where a file came from. The connection uses [MCP](https://modelcontextprotocol.io), an open standard. We use Claude Desktop here.

## What you need

- [Claude Desktop](https://claude.ai/download), signed in
- [The .NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Git](https://git-scm.com/downloads)
- About ten minutes

Commands are given for **Windows** (PowerShell, not the old Command Prompt) and **macOS** (Terminal). Use the set for your computer. Steps 2, 3 and 4 must be run from inside the `corpus-demo` folder, so keep the same window open and do not change folders.

## Step 1: get and build corpus-cli

Everything goes in one folder, `corpus-demo`, in your home folder.

Windows:

```powershell
mkdir $HOME\corpus-demo
cd $HOME\corpus-demo
git clone -b milestone-1-search https://github.com/BillKrat/corpus-cli.git
dotnet build corpus-cli\CorpusCli.slnx -c Release
```

macOS:

```sh
mkdir ~/corpus-demo
cd ~/corpus-demo
git clone -b milestone-1-search https://github.com/BillKrat/corpus-cli.git
dotnet build corpus-cli/CorpusCli.slnx -c Release
```

**You should see** `Build succeeded`.

## Step 2: get one book

The texts come from the [CatholicCorpus](https://catholiccorpus.org) project. The full text collection is several gigabytes. You do not need it to try this: we will download one file, the Douay-Rheims Bible, about 4.5 MB.

Windows:

```powershell
curl.exe -L --create-dirs -o corpus-text\01_git_repos\ebible\corpus\eng-engDRA.txt https://huggingface.co/datasets/CatholicCorpus/catholiccorpus-text/resolve/main/01_git_repos/ebible/corpus/eng-engDRA.txt
```

macOS:

```sh
curl -L --create-dirs -o corpus-text/01_git_repos/ebible/corpus/eng-engDRA.txt https://huggingface.co/datasets/CatholicCorpus/catholiccorpus-text/resolve/main/01_git_repos/ebible/corpus/eng-engDRA.txt
```

## Step 3: check that it works, before any AI

Search for a few words you know are in there.

Windows:

```powershell
$env:CORPUS_ROOT = "$PWD\corpus-text"
dotnet corpus-cli\src\CorpusCli.Host\bin\Release\net10.0\corpus.dll search "upon this rock I will build"
```

macOS:

```sh
export CORPUS_ROOT="$PWD/corpus-text"
dotnet corpus-cli/src/CorpusCli.Host/bin/Release/net10.0/corpus.dll search "upon this rock I will build"
```

**You should see** one match, on line 23759, with two lines of context on each side:

```text
01_git_repos/ebible/corpus/eng-engDRA.txt:23759:And I say to thee: That thou art Peter; and upon this rock I will build my church, and the gates of hell shall not prevail against it.
```

That is the whole idea: the words, the file they are in, and the line. If you got this, the hard part is done.

## Step 4: connect it to Claude Desktop

Claude Desktop needs to know how to start corpus-cli. This command prints the settings with the paths for your computer already filled in. It changes nothing.

Windows:

```powershell
@{ mcpServers = @{ corpus = @{ command = (Get-Command dotnet).Source; args = @("$PWD\corpus-cli\src\CorpusCli.Host\bin\Release\net10.0\corpus.dll", 'mcp'); env = @{ CORPUS_ROOT = "$PWD\corpus-text" } } } } | ConvertTo-Json -Depth 5
```

macOS:

```sh
printf '{\n  "mcpServers": {\n    "corpus": {\n      "command": "%s",\n      "args": ["%s", "mcp"],\n      "env": { "CORPUS_ROOT": "%s" }\n    }\n  }\n}\n' "$(command -v dotnet)" "$PWD/corpus-cli/src/CorpusCli.Host/bin/Release/net10.0/corpus.dll" "$PWD/corpus-text"
```

Then:

1. In Claude Desktop, open **Settings**, then **Desktop app**, then **Extensions**. Under **Local MCP servers** click **Edit Config**. This shows you a file called `claude_desktop_config.json`. (Older versions of the app call this **Settings**, then **Developer**, then **Edit Config**.) If you cannot find the button, the file is at `%APPDATA%\Claude\claude_desktop_config.json` on Windows and `~/Library/Application Support/Claude/claude_desktop_config.json` on a Mac.
2. **Quit Claude Desktop completely before you change anything.** On Windows, quit from the icon in the system tray; on a Mac, use Cmd+Q. Closing the window is not enough. Claude rewrites this file when it exits, so a change saved while it is still running can be silently undone.
3. With Claude closed, open the file in any text editor. If it is empty or contains only `{}`, replace it with what the command printed. If it already has an `mcpServers` section, add only the `corpus` entry inside that section. Save the file.
4. Open Claude Desktop again.

## Step 5: ask

Start a new chat and paste:

> Using the corpus tools, what did Jesus say to Peter at Caesarea Philippi in the Douay-Rheims? Quote it, and give me the file and line numbers.

Claude may ask permission to use the tools. All four are read-only.

**You should see** a collapsed entry above the answer, labelled "Used Corpus" in Claude Desktop. Open it: it shows the `corpus_search` call and the lines that came back. Claude may also call `corpus_read`. Then it answers with Matthew's account and line numbers around 23754 to 23763. The wording of the answer will differ from run to run. The quoted lines should not.

## Step 6: check its work

This is the part that makes it research. Take a line number from the answer and read it yourself, in the window from step 3.

Windows:

```powershell
dotnet corpus-cli\src\CorpusCli.Host\bin\Release\net10.0\corpus.dll read 01_git_repos/ebible/corpus/eng-engDRA.txt -n 23754 -l 10
```

macOS:

```sh
dotnet corpus-cli/src/CorpusCli.Host/bin/Release/net10.0/corpus.dll read 01_git_repos/ebible/corpus/eng-engDRA.txt -n 23754 -l 10
```

If the lines match the quotation, the citation is good. If they do not, you have caught it, in about five seconds.

## More questions to try

- Find every place in this Bible where someone is told "fear not". How many are there, and who is speaking in three of them?
- What does the text say about the keys of the kingdom? Cite each place.
- Read the lines around "Whom do men say that the Son of man is" and tell me what answers the disciples report.

## Good to know

- **It searches for words, not ideas.** The AI is good at trying several wordings for you. If it says something is not there, ask it to try other words. Older texts say "shew" for show, and Latin texts often print `iustitia` where you might type `justitia`.
- **A citation proves where the words came from, not that the file is a good copy.** Some files in the wider corpus were scanned from old books and contain errors.
- **A licence claim in an answer is not a corpus fact.** If Claude says a text is public domain, check whether it called `corpus_provenance`. If it did not, that sentence came from its own memory, not from the corpus. Ask it to check provenance, or run the `provenance` command yourself.
- **"Unknown" provenance is normal.** If a file has no source record, the tool says so and does not guess a licence. Check before you republish anything.
- **Your files stay on your computer, but what the AI reads goes to the AI service.** The lines that corpus-cli returns become part of your conversation with Claude.

## If something does not work

| What you see | Try |
|---|---|
| `dotnet` is not recognised | Install the .NET 10 SDK, then open a new terminal window |
| The search is slow, or shows files you did not download (a Quarantine or Aquinas folder, say) | `CORPUS_ROOT` points at a folder that is too big, such as your whole home folder. It must be the `corpus-text` folder inside `corpus-demo`. Check with `echo $env:CORPUS_ROOT` (Windows) or `echo $CORPUS_ROOT` (macOS) |
| The search says the corpus is not readable | Set `CORPUS_ROOT` again (step 3); it is forgotten when you close the window |
| Claude does not mention any corpus tools | Open the config file again. If your `corpus` entry is gone, Claude overwrote it when it exited: quit Claude completely, then edit and save, then reopen. If it is there, check that it is valid JSON |
| Claude answers without searching | Start your question with "Using the corpus tools" |

## Where to go next

Point `CORPUS_ROOT` at a larger folder of the [CatholicCorpus text](https://huggingface.co/datasets/CatholicCorpus/catholiccorpus-text) and the same four tools work over all of it. To see how it was built and why, read [the first post in the series](https://www.global-webnet.com/post/rag-dci-what-we-are-building).
