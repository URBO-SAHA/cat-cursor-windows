# Cat Cursor for Windows and Linux

Your mouse pointer, replaced by a little cat that runs after your mouse. Or a fox. Or a caped superhero that leaves lightning behind.

![Characters running and talking](docs/demo.gif)

**[Download for Windows](../../releases/latest/download/Cat-Cursor-Windows.zip)** (10 or 11) · **[Download for Linux](../../releases/latest/download/Cat-Cursor-Linux.tar.gz)** (64-bit Intel/AMD, X11) · free, nothing else to install

> This is a community version of [**Cat Cursor** by brocketdesign](https://github.com/brocketdesign/cat-cursor), who made the original Mac and Windows apps. It adds the six superheroes to Windows, and a Linux version. The idea comes from the "Cat cursor" concept by [**bitan paul (@bitan_builds)**](https://x.com/bitan_builds/status/2136065279038029899). See [Credits](#credits).

**Contents:** [Install on Windows](#install-on-windows) · [Install on Linux](#install-on-linux) · [How to use it](#how-to-use-it) · [What it does](#what-it-does) · [Superheroes](#6-superheroes) · [Make your own](#make-your-own) · [Is it safe?](#is-it-safe) · [Build it](#build-it-yourself) · [Credits](#credits) · [License](#license)

## Install on Windows

1. [Download the zip](../../releases/latest/download/Cat-Cursor-Windows.zip), right-click it and choose **Extract All**.
2. Open **Cat Cursor.exe**.
3. Windows shows a blue warning, because the app isn't signed (that needs a paid certificate). Click **More info > Run anyway**.

The cat's icon now sits next to the clock. Next: [how to use it](#how-to-use-it).

**To remove it:** turn off **Open when I sign in**, quit from the icon, and delete the file. Your own characters are kept in `%APPDATA%\Cat Cursor`; delete that folder too if you don't want them.

## Install on Linux

1. [Download the file](../../releases/latest/download/Cat-Cursor-Linux.tar.gz) and unpack it.
2. Open a terminal in the unpacked `cat-cursor` folder and run:

```sh
./install.sh
```

Then open **Cat Cursor** from your applications menu. It installs for you alone, without administrator rights. Next: [how to use it](#how-to-use-it).

**It needs an X11 session.** Wayland doesn't let apps see where your mouse is, so there the cat can't follow it, and the app tells you so. To find out which one you have, run:

```sh
echo $XDG_SESSION_TYPE
```

If it says `wayland`, look for a session with "X11" or "Xorg" in its name on the sign-in screen. Linux Mint, Xfce and MATE normally use X11. Some newer desktops, such as recent GNOME versions, only offer Wayland.

**No icon in the panel?** Some desktops, such as plain GNOME, hide these icons. Opening Cat Cursor again always shows its window, and there are commands you can give your own shortcuts:

```sh
~/.local/bin/cat-cursor --help
```

**To remove it**, run this in the unpacked folder:

```sh
./install.sh --remove
```

Your own characters stay in `~/.config/Cat Cursor`.

![The Linux app, with a hero running across the screen](docs/linux.png)

## How to use it

| To do this | Do that |
|---|---|
| Turn the cat on or off | Press **Ctrl + Alt + Shift + C** |
| Choose or change a character | Click the cat's icon next to the clock (Windows) or in the panel (Linux), then pick one under **Styles** |
| Throw a ball of yarn, mute the sounds, quit | Right-click the icon |
| Change the size, see-through level or sounds | **Cursor** tab |
| Keep your normal arrow | **Cursor** tab > turn off **Hide the normal arrow** |
| Start it with your computer | **Cursor** tab > **Open when I sign in** |

The **Style** tab changes how your character looks:

![The Style tab on Windows](docs/windows-style.png)

The **Cursor** tab changes how it behaves:

![The Cursor tab on Windows](docs/windows-settings.png)

The Linux app has the same tabs:

![The Cursor tab on Linux](docs/linux-settings.png)

## What it does

![Every reaction](docs/reactions.png)

| You | The cat |
|---|---|
| Move | Walks or runs after the pointer |
| Click | Taps with a paw |
| Drag | Pulls with both paws |
| Scroll | Rolls up |
| Change the volume | Talks |
| Shake gently | Purrs |
| Shake hard | Falls over, dizzy |
| Open an app | Waits with you |
| Go away | Sits, then sleeps |

There is also a ball of yarn. Drag it, throw it, or let the cat bump into it:

![A cat and its ball of yarn](docs/yarn.png)

## 6 superheroes

![The heroes running and tapping, drawn by the Windows app](docs/windows-heroes.png)

Move fast or click to see their powers. They're at the end of the **Styles** row.

![Each hero's power, on a real screen](docs/powers.png)

| Hero | Power |
|---|---|
| Voltpaw | Lightning |
| Emberfox | Fire |
| Frostbun | Ice |
| Bouldor | Earthquake |
| Duskclaw | Shadow |
| Novahound | Stardust |

## 12 more characters

![The built-in characters](docs/characters.png)

## Make your own

![The customize window](docs/windows-customize.png)

Change the colours, pattern, eyes, ears, tail and accessories. Add a cape, a hero suit or a power. Use any emoji or your own picture, or press **Surprise me**.

![Using an emoji as your character](docs/windows-emoji.png)

## Is it safe?

- It never goes online. There is no network code in it.
- It needs no administrator rights.
- On Linux, "sign in" adds one file, `~/.config/autostart/cat-cursor.desktop`.
- It never reads what you type. To step aside while you type, it only checks that there was input that didn't come from the mouse.
- On Windows, its only registry entry is the one for **Open when I sign in**, and only if you turn that on.
- If the app is ever killed, you get your normal arrow back: a small helper does it on Windows, the system itself on Linux.
- GitHub builds every release from the code here, and only publishes it when the tests pass on Windows and Linux. To check your download, compare it with the `.sha256` file in the [release](../../releases/latest). On Linux use `sha256sum`, on Windows:

```powershell
Get-FileHash Cat-Cursor-Windows.zip
```

Found a problem? See [SECURITY.md](SECURITY.md), or open an issue.

## Build it yourself

You need the [.NET SDK](https://dotnet.microsoft.com/download): 8 or later for Windows, 10 or later for Linux.

```powershell
dotnet build windows -c Release -o out
```

The app is then `out\Cat Cursor.exe`. On Linux or a Mac, add `-p:EnableWindowsTargeting=true` and use Microsoft's own .NET SDK.

For Linux:

```sh
dotnet publish linux -c Release -r linux-x64 -o out
```

Most of the code is shared: `linux/` compiles the characters, moves, reactions, powers and shaders from `windows/`, and only has its own code for the screen, mouse, sound and window.

| File in `windows/` | What's in it |
|---|---|
| `Pose.cs` | The moves |
| `Rig.cs` | The bones |
| `Renderer.cs`, `cat.hlsl` | The GPU drawing |
| `Powers.cs`, `sparks.hlsl` | The superheroes' powers |
| `Follower.cs` | Reactions to the mouse |
| `Overlay.cs` | The see-through windows on the screen |
| `Style.cs` | The built-in characters |
| `Studio.cs` | The customize window |
| `SelfTest.cs` | The tests |

The checks run without touching your settings:

```powershell
$env:CATCURSOR_DIR = "$env:TEMP\cat-test"; & "out\Cat Cursor.exe" --logictest "$env:TEMP\logic.txt"
```

**On a Mac?** Get the app from [the original project](https://github.com/brocketdesign/cat-cursor). Its Mac source code is also here, unchanged, in `Sources/`.

## Credits

- **[brocketdesign](https://github.com/brocketdesign)** made [Cat Cursor](https://github.com/brocketdesign/cat-cursor): the characters, drawings, animation, sounds, the Mac app and the first Windows app. Nearly everything you see is their work.
- **[bitan paul (@bitan_builds)](https://x.com/bitan_builds)** came up with the ["Cat cursor" concept](https://x.com/bitan_builds/status/2136065279038029899) that inspired it all.
- **Urbo Saha** brought the superheroes, capes, suits and powers from the Mac app to Windows, and made the Linux version, with help from Claude Code.
- The Linux app uses [Avalonia](https://github.com/AvaloniaUI/Avalonia), [SkiaSharp](https://github.com/mono/SkiaSharp) and [.NET](https://github.com/dotnet/runtime), all under the MIT license, with [Skia](https://skia.org) (BSD) and [HarfBuzz](https://github.com/harfbuzz/harfbuzz) (MIT) inside.

## License

The app is free.

- **Urbo Saha's work** is under the [MIT License](LICENSE): the Linux app, the Windows port of the superheroes, the added tests, the build setup and these docs.
- **brocketdesign's work** isn't covered by it: the original code, characters, drawings and sounds. The original project has no license, so ask [its author](https://github.com/brocketdesign/cat-cursor) before you reuse those parts.

[NOTICE.md](NOTICE.md) has the details.
