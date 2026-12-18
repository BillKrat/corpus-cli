# Teaching posts

A running series that explains the ideas behind corpus-cli as the code is written: retrieval, Direct Corpus Interaction, and the layered design. Each post is markdown, self-contained, and written to be published later on a blog.

## Conventions

- Files are numbered in reading order: `001-<slug>.md`, `002-<slug>.md`.
- Front matter (the block between the two `---` lines) holds the blog form fields, ready to copy: `title`, `slug` (unique, lowercase, hyphenated), `description` (plain text for search engines and search snippets, about 150 characters), `category`, `tags`, plus `date`, `series`, `status` (`draft` until the owner approves it) and `publish-as`. **It is not part of the post body.** The body starts after the closing `---` and has no `#` title line, because the blog shows the title field above the body.
- **Publishing in ai-research-blog:** paste the body into the editor's **Markdown view**, not the visual editor. Pasting raw Markdown into the visual editor turns it into plain text with escaped characters (`>` becomes `&gt;`, backticks and brackets get backslashes, table rows split apart), which breaks quotes, links, tables and code blocks. Set the title, category and tags in the form from the front matter.
- Stick to Markdown the blog renders: headings, lists, tables, fenced code, links, inline code, and `mermaid` fenced diagrams (check a new diagram renders before publishing). Avoid in-page `#anchor` links (heading ids are not generated) and dollar signs that could be read as math: write "1,440 USD".
- Posts are drafted by an AI coding assistant and say so in a short note at the top. The owner reviews, edits and publishes.
- Claims about the DCI paper cite it; claims about this project's corpus come from measurements we ran, and say what was measured. Anything illustrative is labelled as illustrative.
- A post is written when a milestone teaches something worth explaining; it lands in the same branch as the code it describes and is reviewed with it.

## Posts

| # | Title | Status |
|---|---|---|
| 001 | exists on global-webnet.com under this title (the blog reports the address as used by it; not Claude's post, so its state is unconfirmed); repo copy updated for 0.1.1 on 2026-12-17, live copy not yet revised |
| 002 | exists on global-webnet.com under this title (the blog reports the address as used by it; not Claude's post, so its state is unconfirmed); repo copy updated for 0.1.1 on 2026-12-17, live copy not yet revised |
| 003 | exists on global-webnet.com under this title (the blog reports the address as used by it; not Claude's post, so its state is unconfirmed); repo copy updated for 0.1.1 on 2026-12-17, live copy not yet revised |
| 004 | exists on global-webnet.com under this title (the blog reports the address as used by it; not Claude's post, so its state is unconfirmed); repo copy updated for 0.1.1 on 2026-12-17, live copy not yet revised |
| 005 | exists on global-webnet.com under this title (the blog reports the address as used by it; not Claude's post, so its state is unconfirmed); repo copy updated for 0.1.1 on 2026-12-17, live copy not yet revised |
| 006 | [What corpus-cli can do today: a hands-on tour, with the tests we ran](006-what-it-can-do-today.md) | published: <https://www.global-webnet.com/post/corpus-cli-hands-on-tour> |
| 007 | [Ask the Bible a question in ten minutes: corpus-cli with Claude Desktop](007-ask-a-question-in-ten-minutes.md) | published: <https://www.global-webnet.com/post/corpus-cli-ask-a-question-in-ten-minutes> |
| 008 | [Search the Catholic texts with Claude: a one-click install for Windows and Mac](008-one-click-install.md) | published: <https://www.global-webnet.com/post/corpus-cli-one-click-install> |
