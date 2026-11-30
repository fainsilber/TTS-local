# TTS-local

Local, offline text-to-speech on Windows for reading Jira, GitHub, Confluence and Word.

| Part | What it does |
|---|---|
| **Kokoro-FastAPI** (Docker, CPU) | Natural-sounding TTS server with an OpenAI-compatible `/v1/audio/speech` endpoint on `localhost:8880` |
| **TtsHotkey** (C# tray app) | Copy text anywhere, press **Ctrl+Alt+S**, and it streams the audio. **Ctrl+Alt+X** stops it. |
| **Read Aloud** (browser extension) | Select text on a Jira, GitHub or Confluence page and have it read aloud through the local server |

## 1. Start the TTS server

Requirements: Docker Desktop.

```powershell
docker compose up -d
```

The first start downloads the image (a few GB). Check that it works:

- Open http://localhost:8880/web for the built-in test page, or
- Run:
  ```powershell
  curl.exe -X POST http://localhost:8880/v1/audio/speech -H "Content-Type: application/json" `
    -d '{\"model\":\"kokoro\",\"input\":\"Hello from Kokoro\",\"voice\":\"af_heart\",\"response_format\":\"mp3\"}' -o hello.mp3
  start hello.mp3
  ```

`restart: unless-stopped` brings the server back after a reboot, as long as Docker Desktop starts at login.

**Without Docker:** clone https://github.com/remsky/Kokoro-FastAPI and run its CPU start script (`start-cpu.ps1`, which uses `uv`). It serves on the same port.

## 2. Hotkey tray app (Word, or anything you can copy)

Requirements: .NET 8 SDK.

```powershell
cd src\TtsHotkey
dotnet run
```

To build a standalone exe:

```powershell
dotnet publish src\TtsHotkey -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

To start it at login, put a shortcut to `publish\TtsHotkey.exe` in `shell:startup`.

**Usage**
- Select the text, press **Ctrl+C**, then press **Ctrl+Alt+S**. Pressing it again while it is speaking stops playback.
- **Ctrl+Alt+X** stops playback.
- Right-click the tray icon to change the voice or speed, or to exit.
- Defaults are in `src/TtsHotkey/appsettings.json`: server URL, voice, speed and hotkeys.

Copied text is cleaned lightly before it is spoken. Code blocks become "(code block)", URLs become "link", and Markdown symbols are removed.

## 3. Browser: Jira, GitHub, Confluence

Install **Read Aloud** ([Chrome](https://chromewebstore.google.com/detail/read-aloud-a-text-to-spee/hdhinadidafjejdhmfkjgnolgimiaplp) or [Edge](https://microsoftedge.microsoft.com/addons/detail/read-aloud-a-text-to-spe/pnfonnnmfjnpfgagnklfaccicnnjcdkm)), then:

1. Open the extension's **Options**, go to **Voice**, and choose **Use my own API key / custom voices** (shown as "OpenAI" in some versions).
2. Set the **API URL** to `http://localhost:8880/v1`, the **API key** to any non-empty text (for example `local`), and the **voice** to `af_heart`.
3. Select the part you want, such as the ticket description or PR comments, then right-click and choose **Read Aloud selected text**.

Alternatively, copy the text and use the hotkey. That works on every site.

## Voices

`af_*` / `am_*` are US English female/male voices, and `bf_*` / `bm_*` are British. Mixes such as `af_bella+af_sky` also work. The full list is at http://localhost:8880/v1/audio/voices.
