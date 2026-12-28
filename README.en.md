<p align="center">
  <img src="assets/app_icon.png" alt="CapyCursor" width="84" />
</p>

<h1 align="center">CapyCursor</h1>

<p align="center">
  <b>Your AI companion right beside your cursor.</b><br />
  A lightweight, local-first 3D desktop pet & AI assistant for Windows.
</p>

<p align="center">
  <a href="README.en.md">English</a> ·
  <a href="README.md">简体中文</a> ·
  <a href="docs/USER_GUIDE.en.md">Full User Guide</a> ·
  <a href="LICENSE">Apache-2.0 License</a> ·
  <a href="SECURITY.md">Security</a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6?style=flat-square" alt="Windows 10/11 x64" />
  <img src="https://img.shields.io/badge/License-Apache--2.0-2EA44F?style=flat-square" alt="Apache-2.0 License" />
  <img src="https://img.shields.io/badge/Language-English%20%7C%20%E4%B8%AD%E6%96%87-F59E0B?style=flat-square" alt="Bilingual" />
  <img src="https://img.shields.io/badge/Privacy-Local%20First%20%C2%B7%20Zero%20Telemetry-6366F1?style=flat-square" alt="Local First" />
</p>

<p align="center">
  <img src="docs/images/hero-en.jpg" alt="CapyCursor — My AI pet follows my cursor" width="540" />
</p>

<!-- Demo video slot: after pushing to GitHub, edit this file on GitHub and drag dist/GitHub上传用视频/CapyCursor-Promo-English-GitHub.mp4 (or 豚豚-晴空蓝-豚豚跟上-GitHub版.mp4) right here to embed a playable HD video with audio. -->

---

## Why CapyCursor?

Using AI on desktop usually means endless alt-tabbing, copy-pasting, and losing focus.

**CapyCursor keeps AI right next to your pointer**—as a lively 3D desktop companion when you're working, and a full local assistant studio when you need deeper help:

- Highlight text and press `Alt+W` to summarize, translate, or rewrite on the spot;
- Press `Alt+S` to snip, extract text with **Windows offline OCR**, or pin up to 5 reference shots on screen;
- Drop files, screenshots, or paragraphs straight onto your pet;
- Send it gently to the screen edge with `Alt + middle click`, or open Studio (`Alt+E`) for multi-assistant chats, Inbox notes, and scheduled daily reports.

---

## Highlights

### 🖱️ Instant capture, zero window hunting
- **Selection & Snipping**: Editable preview on `Alt+W` with customizable prompt buttons; `Alt+S` snipping with local OCR, copy, save, and desktop pinning.
- **Drag & Drop onto your Pet**: Drop text, images, or up to 8 files directly onto your companion—even when docked at the screen edge.
- **Clipboard & Voice Dictation**: `Alt+V` clipboard history with multi-select merge or one-by-one paste; `Alt+R` dictation bar that cleans up phrasing without ever pressing Enter for you.

### 🐾 Expressive 3D Desktop Companions
- **13 Built-in 3D Pets**: Classic Capy, Onsen Capy, Flan Capy, HiveNex Bee, Zen Panda, Lop Bunny, Peach Corgi, and more—rendered natively with zero heavy 3D engine overhead.
- **Alive to What You Do**: Looks up with puppy eyes while you drag windows or files, hugs a melon if you pause beside it, peeks out from the screen edge, and auto-hides during full-screen apps or games.
- **Create Your Own**: Describe a look in chat to sculpt a new 3D pet that inherits all 20 animations, or generate/import a 3×3 sprite pose sheet.

### 📅 Local Inbox, Reminders & Scheduled Reports
- **Daily Inbox & "Later" Reminders**: Save snippets from anywhere on your PC and get gentle pet-bubble reminders (10 min, 5:30 pm, or tomorrow 9 am) that survive restarts.
- **One-Line Scheduled Tasks**: Type `Every Friday at 4 pm summarize progress` to review and schedule recurring summaries or daily reports—quietly delivered to the chosen chat.
- **Works Offline Out of the Box**: To-dos, timers, local OCR, file lists, and clipboard tools need no API key.

### 🧠 Multi-Assistant Studio & Local-First Privacy
- **5-Tab Daylight Studio (`Alt+E`)**: Chat, Team, Pet Market, Pet Studio, and Preferences with instant **English / Simplified Chinese** switching and three soft daylight paper themes.
- **Bring Your Own Model**: Works with OpenAI-compatible APIs and local servers. Keys stay protected by your Windows account (DPAPI).
- **Local-First & Zero Telemetry**: Data stays in `%LOCALAPPDATA%\CapyCursor`. High-impact or external actions ask for confirmation first.

---

## Screenshots

<table>
  <tr>
    <td align="center" width="50%">
      <img src="docs/images/studio-en.png" alt="Studio Home" /><br />
      <sub><b>Daylight Studio</b> · Multi-assistant workspace, history, and drawer tabs</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/images/quick-ask-en.png" alt="Quick Ask" /><br />
      <sub><b>Quick Ask (Alt+Q)</b> · Snip, translate, drop files, or save offline to-dos</sub>
    </td>
  </tr>
  <tr>
    <td align="center" width="50%">
      <img src="docs/images/pet-actions-en.png" alt="Pet Studio Actions" /><br />
      <sub><b>Pet Studio</b> · 20 real-time 3D animations with cursor-tracking gaze</sub>
    </td>
    <td align="center" width="50%">
      <img src="docs/images/all-pets.png" alt="13 Built-in Pets" /><br />
      <sub><b>13 Built-in 3D Pets</b> · Plus chat-driven pet sculpting & 3×3 pose sheets</sub>
    </td>
  </tr>
</table>

---

## Quick Start

### Portable Release (No Install Required)
1. Download and extract the latest Windows x64 portable archive from **Releases** (keep the `engine` folder next to `CapyCursor.exe`).
2. Run `CapyCursor.exe` (Node.js runtime is already bundled).
3. Press `Alt+Q` to try offline to-dos and timers, or open **Preferences → Models** to connect your own model provider.

### Key Shortcuts

| Shortcut | Action |
| --- | --- |
| `Alt+Q` | Toggle Quick Ask |
| `Alt+W` | Preview & act on selected text |
| `Alt+S` | Snip screen, local OCR, or pin screenshot |
| `Alt+E` | Toggle Studio |
| `Alt+V` / `Alt+R` | Clipboard history / Voice dictation |
| `Alt + middle click` | Send pet to the edge or call it back |
| `Alt+H` | Hide or restore pet & all windows |

> For complete details on voice commands, scheduled daily reports, clipboard multi-paste, custom actions, and privacy paths, see the 👉 **[Full User Guide (USER_GUIDE.en.md)](docs/USER_GUIDE.en.md)**.

---

## Build from Source

Requires **Windows 10/11 (x64)** (uses the built-in `.NET Framework 4.x` C# compiler) and **64-bit Node.js 22+**.

```powershell
# Compile and run all 27 automated verification suites (isolated, safe)
.\build.ps1 -Test

# Build a self-contained portable package in dist\CapyCursor-Portable\
.\build.ps1 -Portable
```

---

## Local Engine & License

- **Local Engine**: Powered by a tailored build of **HiveNex** (also created by **Rry**). As the copyright holder of both projects, Rry licenses the bundled engine copy distributed with CapyCursor under this repository's Apache License 2.0.
- **License**: Released under **[Apache License 2.0](LICENSE)** (Copyright © 2026 **Rry**). Personal and commercial use, modification, and redistribution are freely allowed; keep [`LICENSE`](LICENSE) and [`NOTICE`](NOTICE) intact, state significant modifications, and use distinct branding for modified releases.
- **More Docs**: [Notice](NOTICE) · [Third-Party Notices](THIRD-PARTY-NOTICES.md) · [Contributing](CONTRIBUTING.md) · [Security Policy](SECURITY.md)
