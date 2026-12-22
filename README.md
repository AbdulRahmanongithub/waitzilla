# Waitzilla

**Your AI is working. You shouldn't be bored.**

Waitzilla plays something fun on your screen while your AI coding agent works, and gets out of the way the moment it's done. It has a see-through background, clicks pass straight through it, and it never takes focus from what you're doing.

![A glowing stickman fighting an army of shadows](docs/stickman-fight.gif)

## What it does

- **Starts and stops by itself.** With Claude Code it appears when you send a prompt and leaves when the reply is done.
- **Stickman fights** with swords, guns, a scythe and a giant, drawn live, with sounds timed to every hit.
- **Make your own fight.** Pick the scenes, their order and the colours, and save as many as you like.
- **More animations:** Street party, Wheelchair duet, Cat vibe and others. Change the characters or use your own photos and GIFs.
- **Add your own video.** A plain or green-screen background is removed, and the video's sound plays along.
- **Add your own music**, or mute it.
- **Your screen, your rules.** Choose its place and size, and which apps it shows in.

![The Edit tab](docs/edit.png)

## Install

You need Windows 10 or 11. Nothing else has to be installed to build it: it uses the C# compiler that comes with Windows.

```powershell
git clone <this repository> waitzilla
cd waitzilla
.\build.cmd
.\Waitzilla.exe
```

[FFmpeg](https://ffmpeg.org) is optional. It's needed to add your own videos and to match the speed to a song: `winget install ffmpeg`.

## Use it with Claude Code

1. Open [`hooks.json`](hooks.json) and replace `C:/path/to/waitzilla` with the folder you cloned into.
2. Copy its `hooks` into `%USERPROFILE%\.claude\settings.json`. If you already have hooks there, add these next to them.
3. Send Claude a prompt.

Two switches in **Settings** change this: turn automatic starting off, or have it start only when your message has a certain word.

## Use it with another AI agent

Any tool that can run a command when it starts and finishes a task can use Waitzilla:

| When | Run |
| --- | --- |
| Work starts | `start.cmd` |
| Work ends | `stop.cmd` |

If the stop command never comes, it leaves by itself after a while (20 minutes unless you change it). Only Claude Code has been tried so far.

## Privacy

Everything stays on your computer. Waitzilla doesn't go online. The Claude Code hook looks at your message only to check for the start word, if you set one, and doesn't store it.

## Project layout

| Path | What it is |
| --- | --- |
| `src/` | The app (C# and WPF) |
| `builtin/` | Characters and fight sounds |
| `installer/` | Makes a one-file installer. Installed copies don't start with Claude yet; use a clone for that |
| `make-*.js`, `make-cat.py` | Generate the music, sounds and cat |

## Credits

- Ravi, Nila, Leo, Maya, Robot and Zombie are from [Kenney's](https://kenney.nl) Toon Characters pack (CC0).
- The other characters, the music and the sounds were made for this project.

## License

[MIT](LICENSE)
