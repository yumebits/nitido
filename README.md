<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/cover-dark.png">
  <img src="docs/cover.png" alt="Nitido: a cleaner Windows that you actually understand">
</picture>

<a href="../../releases/latest/download/Nitido.zip"><img src="docs/download.png" width="372" alt="Download Nitido for Windows"></a>

**[Leer en español](README.es.md)** · **[Report a problem or suggest something](../../issues/new/choose)**

I wanted something like WinUtil that also told me what each change does before making it, so I ended up building one. Nitido removes ads, telemetry, AI and preinstalled apps from Windows 10 and 11, and every tweak can be undone.

> **Beta.** I've only been able to test it on very few PCs. Create a restore point first (the app offers it) and tell me what breaks.

## Try it

1. Download [`Nitido.zip`](../../releases/latest/download/Nitido.zip). The green **Code** button only gives you the source code, without the program.
2. Right-click the file, choose **Extract All** and open `Nitido.exe` inside the `Nitido` folder. It isn't signed yet, so SmartScreen may show a warning: **More info > Run anyway**.
3. Pick the mode suggested for your PC. You see the full list and can uncheck anything before it runs.

Changed your mind? **History > Undo everything** puts each value back the way it was. It doesn't bring back deleted files or removed apps.

## What it does

- **Six modes**: Recommended, Modest PC, Gamer, Maximum privacy, No AI and Fewer processes. Each one says what you lose.
- **More than 70 tweaks on Windows 11.** Each one shows the exact registry value, what it says now and what it would become.
- **Less AI**: turns off Copilot, Recall, Click to Do, the Windows AI service and the AI in Edge, Chrome, Notepad and Paint.
- **Tells you if something changed**: if an update moved a tweak or brought an app back, you see it when you open Nitido, and you decide.
- **Cleanup, startup, apps, DNS and repair**, plus a full-screen launcher and F-key remapping.

### Cleans up after other optimizers

Windows Update turned off, grayed-out options, disabled services: Nitido finds them, shows each value and lets you choose what to remove. It can also block a single problem update without turning off the rest.

![List of blocks left by other programs, with checkboxes](docs/leftovers.png)

### Tells you why the PC is slow

Hard drive instead of SSD, low memory, a full disk, a monitor running below its refresh rate. It can also measure memory, processes and startup time before and after, and says so when nothing really changed.

![Diagnostics page](docs/diagnostics.png)

### 90 themes

Light, dark or same as Windows, tinted, pure or glass background, 15 colors.

![Four of the themes](docs/temas.png)

## What it doesn't do

- Turn off Windows Defender, the firewall or Windows Update for good.
- Turn off memory integrity. It shows its status, what it protects and what it may cost.
- "Clean" the registry or promise FPS without evidence. Turning off background things frees some RAM; it rarely raises FPS.

## Trust

- **No telemetry, accounts or ads.** It only goes online when you install programs, search for Windows updates, measure DNS or check for a new version (off by default).
- **Reports are never sent on their own.** You see the text, copy it and paste it yourself.
- **You can build it yourself**: `Compilar.cmd` uses the compiler that already comes with Windows.
- **Released files are built by GitHub Actions from this code.** To check a download: `gh attestation verify Nitido.zip --repo yumebits/nitido`

I'm not a programmer by trade: I decide what Nitido does and how it should feel, and AI helps me write the code. That's why the code is open, every value is visible and every tweak can be undone. If you know Windows well, please take a look and tell me what I got wrong.

## Help out

It speaks Spanish, English, Chinese (简体中文), Japanese (日本語) and Korean (한국어). The last three were translated with AI and need a native speaker. Translations are plain text files: see [CONTRIBUTING.md](CONTRIBUTING.md).

## License

[GPL-3.0](LICENSE). Third-party notices in [AVISOS.md](AVISOS.md).
