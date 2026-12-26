<p align="center"><img src="docs/images/flower.png" alt="" height="200"></p>
<h1 align="center">Busy Physalis</h1>
<p align="center"><a href="README.md">Русский</a> · <b>English</b></p>

Keeps the screen on and the computer awake. A small program for Windows that lives as a lantern near the clock. It was called LockBlock.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/en/window-dark.png">
  <img src="docs/images/en/window-light.png" alt="The window of Busy Physalis: the lantern burns, the screen stays on" width="792">
</picture>

## How to use it

Start it, and that is all: protection turns on by itself. **While the lantern burns, the screen stays on.** Turn protection off, and the berry falls out of the lantern and goes dark; the screen follows the settings of Windows again.

- A click on the lantern near the clock opens the menu: protection on or off, settings, exit.
- A double click opens the window of the program.
- The cross only hides the window, protection goes on. Exit in the menu closes the program.
- A hint near the clock tells about every change.

<img src="docs/images/en/menu.png" alt="The menu near the clock" width="300"> <img src="docs/images/en/hint.png" alt="The hint: the screen stays on" width="320">

Busy Physalis asks Windows for this in the usual way, as a video player does during a film. It does not move the mouse or press keys. So a rule of your organization or of a remote desktop may be stronger: then the screen locks anyway.

## Installation

Download `BusyPhysalis-…-win-x64-setup.exe` from [Releases](https://github.com/IavnFGV/LockBlock/releases) and run it. It needs Windows 10 or 11 (x64), no administrator rights, and .NET is already inside.

If you have LockBlock 1, close it first: right-click its icon, Exit. If it started together with Windows, Busy Physalis now does.

## Settings

- **Protection:** turn it on at start, start the program with Windows, show a hint near the clock.
- **Look:** light or dark, colors, language (English, Russian, changes at once), animation. At the very bottom, Reset settings makes all of them as at the first start.

![Look](docs/images/en/look.png)

The settings are in `%LOCALAPPDATA%\LockBlock`. They stay when the program is updated or removed. If the file of settings is broken or is of a newer version, the program opens with the usual ones and keeps the file beside them as `settings.broken.json`.

## Updates and feedback

- **Update:** the program shows the installed version, the new one and what has changed, with a button to update. While the new version is being installed, a new lantern is put together rib by rib beside the percentage, and then the program opens by itself. If the installation fails, the old version opens and offers to send a report. The program asks GitHub for the list of versions after the start, once a day and when you open this page. Its own checks can be turned off there. It downloads only when you press the button.
- **Write to the developer:** a message is sent only when you press the button, and you see everything in it first. If it cannot be sent, an archive is saved to the disk.
- **If something breaks:** the program has closed because of an error, or runs and does not answer – a window opens where you can update and write to the developer. After a failure protection is off until you start Busy Physalis again.
- **The journal** holds the start and the exit, the chosen settings, when protection went on and off, locks and sleep, the answers of GitHub and their time, the version of Windows, the sizes of the screens and errors. There are no names, no paths and nothing of what is on your screen. It stays on your computer and leaves it only together with your message.
- **On the network** the program turns only to GitHub and to the author's feedback server.

## Why Physalis

Physalis is a lantern plant: its berry hides inside an orange husk. In Japan such lanterns are offered at the Bon Festival to help guide the souls of the dead. The program keeps a light on too: while the lantern burns, the screen does not go dark. Its hero is the lantern itself.

It grows in the [Busy Garden](https://github.com/IavnFGV/busy-garden), a family of small programs by one author.

The code, how to build it and its parts are described in the [Russian README](README.md#разработка). Licence: [AGPL-3.0](LICENSE).
