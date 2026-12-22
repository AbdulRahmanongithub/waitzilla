<img src="docs/logo.svg" width="112" alt="">

# Waitzilla

**Your AI is working. You shouldn't be bored.**

Waitzilla plays something fun on your screen while your AI coding agent works, and gets out of the way the moment it's done. It has a see-through background, clicks pass straight through it, and it never takes focus from what you're doing.

![A glowing stickman fighting an army of shadows](docs/stickman-fight.gif)

## What it does

- **Starts and stops by itself.** It works with Claude Code, Codex, Gemini CLI, Cursor and GitHub Copilot CLI. It appears when you send a prompt and leaves when the reply is done.
- **Stickman fights** with swords, guns, a scythe and a giant, drawn live, with sounds timed to every hit.
- **Make your own fight.** Pick the scenes, their order and the colours, and save as many as you like.
- **More animations:** Street party, Wheelchair duet, Cat vibe and others. Change the characters or use your own photos and GIFs.
- **Add your own video.** A plain or green-screen background is removed, and the video's sound plays along.
- **Add your own music**, choose which part of the song plays, or mute it.
- **Your screen, your rules.** Choose its place and size, and which apps it shows in.

![The Edit tab](docs/edit.png)

## Install

You need Windows 10 or 11.

### The easy way: let your AI do it

Copy this, paste it into your AI coding agent (such as Claude Code) and send it:

```text
Install Waitzilla for me by following its README: https://github.com/AbdulRahmanongithub/waitzilla
```

When Waitzilla opens and asks whether to play while your AI works, press **Yes**. Then restart your AI agent and send it a message. The fight starts!

The AI has to be able to run commands on your computer. A chat website can't install it, so use the steps below instead.

<details>
<summary><b>Steps for the AI agent</b></summary>

1. Check that this is Windows 10 or 11. Waitzilla doesn't run on Mac or Linux, so stop and say so there.
2. Tell the user you're about to download and install Waitzilla from this repository's releases page, that the installer isn't signed, and that it needs no administrator rights. Go on only if they agree. If they'd rather not use the installer, follow "Build it yourself" below.
3. Run this in PowerShell:

   ```powershell
   $ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
   [Net.ServicePointManager]::SecurityProtocol = 'Tls12'
   $setup = Join-Path $env:TEMP 'Waitzilla-Setup.exe'
   Invoke-WebRequest -UseBasicParsing 'https://github.com/AbdulRahmanongithub/waitzilla/releases/latest/download/Waitzilla-Setup.exe' -OutFile $setup
   $p = Start-Process $setup -ArgumentList '/quiet' -PassThru -Wait
   if ($p.ExitCode -ne 0) { throw 'Waitzilla did not install.' }
   Start-Process "$env:LOCALAPPDATA\Programs\Waitzilla\Waitzilla.exe"
   ```

4. Tell the user to press **Yes** in the Waitzilla window to connect their AI agents. Don't press it for them, and don't edit the agents' settings yourself.
5. Tell them to restart their AI agent and send a message. In Codex, they also need to type `/hooks` and trust Waitzilla.

</details>

### Install it yourself

1. Download [**Waitzilla-Setup.exe**](https://github.com/AbdulRahmanongithub/waitzilla/releases/latest/download/Waitzilla-Setup.exe).
2. Open it and press **Install**. It doesn't need administrator rights.
3. Press **Open Waitzilla**, then **Yes** to connect your AI agents.
4. Restart your AI agent and send it a message.

The installer isn't signed, so Windows may show an "unknown publisher" warning. If you'd rather not run it, build Waitzilla yourself.

### Build it yourself

Nothing else has to be installed: it uses the C# compiler that comes with Windows.

```powershell
git clone https://github.com/AbdulRahmanongithub/waitzilla.git waitzilla
cd waitzilla
.\build.cmd
.\Waitzilla.exe
```

[FFmpeg](https://ffmpeg.org) is optional. It's needed to add your own videos and to match the speed to a song: `winget install ffmpeg`.

## Connect your AI agent

The first time you open Waitzilla, it finds the AI agents on your computer and asks whether to play while they work. You can switch each one on or off later in **Settings**.

| Agent | What Waitzilla changes | Tried with the real agent |
| --- | --- | --- |
| Claude Code | `~/.claude/settings.json` | Yes |
| Codex | `~/.codex/hooks.json` (then type `/hooks` in Codex to trust it) | Not yet |
| Gemini CLI (0.26 or newer) | `~/.gemini/settings.json` | Not yet |
| Cursor | `~/.cursor/hooks.json` | Not yet |
| GitHub Copilot CLI | `~/.copilot/hooks/waitzilla.json` | Not yet |

The ones marked "Not yet" follow each agent's published hook format. If one doesn't work for you, please open an issue.

Your other settings and hooks stay as they are, and a copy of the file is saved next to it as `.before-waitzilla` before the first change. If you move the Waitzilla folder, switch your agents off and on again.

### Any other agent

If your tool can run a command when it starts and finishes a task, give it these. **Settings** has them with the full path, ready to copy.

| When | Run |
| --- | --- |
| Work starts | `start.cmd` |
| Work ends | `stop.cmd` |

If the stop command never comes, Waitzilla leaves by itself after a while (20 minutes unless you change it).

## Privacy

Everything stays on your computer. Waitzilla doesn't go online. When an agent starts it, it looks at your message only to check for the start word, if you set one, and doesn't store it.

## Project layout

| Path | What it is |
| --- | --- |
| `src/` | The app (C# and WPF) |
| `waitzilla.ps1` | What the agents run to start and stop it |
| `builtin/` | Characters and fight sounds |
| `installer/` | Makes a one-file installer |
| `make-*.js`, `make-cat.py` | Generate the music, sounds and cat |

## Credits

- Ravi, Nila, Leo, Maya, Robot and Zombie are from [Kenney's](https://kenney.nl) Toon Characters pack (CC0).
- The other characters, the music and the sounds were made for this project.

## License

[MIT](LICENSE)
