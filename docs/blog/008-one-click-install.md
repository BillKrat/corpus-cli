---
title: Search the Catholic texts with Claude: a one-click install for Windows and Mac
slug: corpus-cli-one-click-install
description: No developer tools needed. Download two files, drag one into Claude Desktop, and ask questions about the Douay-Rheims Bible with answers that cite the file and line.
categories: Corpus CLI, AI
tags: MCP, AI, Tutorial, Citations, Install
---

> Drafted by Claude (an AI coding assistant), then followed step by step by the project owner before publishing.

This is the short way in. You will install a small extension into Claude Desktop, give it a folder of texts, and then ask questions in an ordinary chat. Each answer quotes the text and tells you the file and line it came from, so you can check it yourself.

You do not need to install anything else, open a terminal, or know how to program. If you are a developer and want to see how it works, the [step-by-step developer walkthrough](https://www.global-webnet.com/post/corpus-cli-ask-a-question-in-ten-minutes) builds it from source.

## What you get

- A Claude Desktop extension called **Corpus: search the Catholic texts**. It only reads, and only the folder you choose. Nothing is sent anywhere by the extension itself.
- A starter pack with two editions of the Douay-Rheims Bible: the 1899 American edition (one verse per line), and the Project Gutenberg edition (every verse labelled, with the notes after each verse).

## Please read this first

- **The extension is not signed or notarised** by Apple or Microsoft. When we tested it, no warning appeared during the install, but Claude Desktop's own install window does say that the extension "will grant … access to everything on your computer" and that the developer has "not been verified by Anthropic". Only install it if you trust the source. The code is public at [github.com/BillKrat/corpus-cli](https://github.com/BillKrat/corpus-cli).
- **What was tested:** Windows 11 (an ARM64 machine, running the Windows 64-bit build) and a Mac with Apple silicon (macOS 26). **Not tested:** Intel Macs, very slow computers, and a bundle downloaded through a browser on a Mac.
- **Only `.txt` files are searched,** one line at a time.
- **The texts are public-domain editions as recorded by their sources.** That is not legal advice. The Gutenberg edition says that outside the United States you should check your own country's law.

## What you need

- [Claude Desktop](https://claude.ai/download), signed in.
- A Windows PC, or a Mac with an Apple chip (M1 or later). To check a Mac: Apple menu, **About This Mac**, and look for "Chip: Apple M…". Intel Macs are not supported yet.

## Step 1: download two files

Go to the [release page](https://github.com/BillKrat/corpus-cli/releases/latest) and download:

1. the extension for your computer:
   - Windows: `corpus-cli-win-x64.mcpb`
   - Mac with an Apple chip: `corpus-cli-mac-arm64.mcpb`
2. the starter pack: `corpus-cli-starter-pack-douay-rheims.zip`

## Step 2: unzip the starter pack

Unzip it anywhere you like, for example in your Documents folder. Inside you will find a folder called **`corpus-text`** and a short `READ-ME-FIRST.txt`. Remember where `corpus-text` is: you will choose it in a moment.

## Step 3: install the extension

1. Open Claude Desktop. Go to **Settings**, then **Desktop app**, then **Extensions**.
2. Drag the `.mcpb` file you downloaded onto that page.
3. A window shows the extension's name and the warning described above. Click **Install**, and then **Install** again when it asks "Do you want to install Corpus: search the Catholic texts?".
4. A window asks for **Folder with your texts**. Click **Browse** and choose the **`corpus-text`** folder from the starter pack. Use Browse: typing a path that starts with `~` does not work. Click **Save**, and **Save** again to confirm.
5. The extension appears as **Disabled**. Switch it to **Enabled**.
6. Start a **new chat**.

## Step 4: ask a question

Paste this into the new chat:

> Using the corpus tools, what did Jesus say to Peter at Caesarea Philippi in the Douay-Rheims? Quote it, and give me the file and line numbers.

**You should see** a small entry above the answer labelled **Used Corpus**. Open it: it shows the search Claude ran and the lines that came back. The answer should quote Matthew's account and name the file `eng-engDRA.txt` with line numbers around 23758 to 23760. Claude's own wording will vary from one try to the next. The quoted lines should not.

If you open the file in the starter pack and go to that line, you will find exactly the same words. That is the point: you do not have to take Claude's word for it.

## More to try

- "Using the corpus tools, find where the Douay-Rheims says 'upon this rock' and show me the notes that follow it in the Gutenberg edition." The Gutenberg edition wraps its lines, so a search for a few words works better than a long phrase.
- "Where did the text you just quoted come from, and what is its licence?" Claude should use the corpus's record of the source. If it names a licence without checking, ask it to check.
- Ask for something that is not in the texts. A good answer says what was searched and that nothing was found. It should not fill the gap from memory unless you ask it to, and then it should say that part is not from the corpus.

## If something does not work

| What you see | What to do |
|---|---|
| The extension says **Disabled** | Switch it to **Enabled**, then start a new chat. |
| Claude does not mention any corpus tools | Start a new chat. If that does not help, quit Claude Desktop completely (not just the window) and open it again. |
| An error says the folder of texts is not set or cannot be found | Open the extension's settings, click **Browse**, and choose the `corpus-text` folder again. |
| An error says the corpus folder has no `.txt` files | You chose the wrong folder, for example the folder above `corpus-text`. Choose `corpus-text` itself. |
| Claude answers without searching | Start your question with "Using the corpus tools". |
| Windows or macOS shows a security warning | We did not see one, but it is possible on your computer. Read it carefully. If you are not sure, do not continue, and [tell us what it said](https://github.com/BillKrat/corpus-cli/issues). |

## Want more texts?

The starter pack is deliberately small. The [CatholicCorpus project](https://catholiccorpus.org) publishes a much larger collection. You can point the extension at a bigger folder of `.txt` files through its settings, but only the texts in the starter pack have been tested with this extension, and the licence of each text is its own: check before you reuse any of it.

## Where this comes from

The texts come from eBible.org (the 1899 Douay-Rheims) and Project Gutenberg (eBook #8300), and each has a small `.source.json` file beside it recording where it came from and under what licence. The extension, corpus-cli, is open source and was built with the help of AI coding assistants.
