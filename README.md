<div align="center">

<img src="assets/icon.png" width="128" alt="Eagle Eye icon: Agent Talon, a pixel-art bald eagle in aviators">

# Eagle Eye

**Check first. Open second.**
*A file checker with a bodyguard: it looks at a file, a folder or a download link before you open it.*

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![No install](https://img.shields.io/badge/install-none%20needed-2ea44f)
![No admin](https://img.shields.io/badge/admin%20rights-never-FFE014)
![Free](https://img.shields.io/badge/price-free-0A0A0A)

</div>

<p align="center"><a href="https://github.com/bronzekneecap70/PixelPosse"><b>🔥 Part of the Pixel Posse</b></a>: eight free Windows helpers with pixel-art mascots. Get them all in one download.</p>

> [!WARNING]
> **This is a very early version.** Not all features are fully tested. Use Eagle Eye at your own risk, and be careful.
> Undo buttons are there to help, but do not count on them.

---

## 🦅 What is this?

You downloaded a mod, a "free skins" pack or an installer a friend sent you. Is it safe to open? Eagle Eye checks it
and gives you one word:

| Word | Meaning |
|---|---|
| ✔ **CLEARED** | Your antivirus found nothing and there are no warning signs. |
| ! **SUSPECT** | Something is not right, for example a program with no known maker from a website. Open it only if you trust where it came from. |
| ✖ **THREAT** | Strong signs of harm: your antivirus flags it, or it is a program in disguise. Move it to quarantine. |
| • **NOT CHECKED** | No warning signs, but the antivirus scan did not run. |

Your guard is **Agent Talon**, a bald eagle secret agent with aviators, an earpiece and a briefcase scanner.
His motto: *"Not on my watch."*

> **Eagle Eye does not change your files unless you say so.** It reads and reports. The only change it makes is
> **Move to Quarantine**, and only after you confirm. **Restore** puts the file back. Eagle Eye never removes
> anything by itself and never needs admin rights.

<div align="center">
<img src="docs/scan-result-dark.png" width="720" alt="Eagle Eye scan result: THREAT, a disguised program inside a zip file">
</div>

---

## 🧭 How it works

### Scan a File

Drop a file on the window, or click **Choose a File**. Drop a folder, or click **Scan a Folder**, to check up to 500
files at once (for example your Downloads folder). In a folder, the problem files come first.

| Check | What it looks for |
|---|---|
| Antivirus | Asks the antivirus that Windows already has (Microsoft Defender, or another one through the Windows scan interface). Eagle Eye has no virus list of its own, and it never lets the antivirus delete anything. |
| File type | A program in disguise: a file named `.pdf` or `.jpg` that is really a program. |
| File name | Name tricks: `photo.jpg.exe`, endings pushed out of sight, invisible letters that flip the name. |
| Maker | The digital signature: who made the file, and whether anybody changed it after that. Checked offline. |
| Came from | The website Windows noted when the file was downloaded. |
| Inside | For zip files: programs, password locks and name tricks inside. Nothing is unpacked. |
| Fingerprint | The SHA-256 code of the file, to compare with the code on the maker's website. |

**Show Details** lists every check, and each line has an ⓘ with a plain explanation.

### Check a Download

Paste a link **before** you click it. Eagle Eye reads the link only (it never opens it) and looks for fake store
names (`steamcommunlty`), hidden addresses, look-alike letters, short links and fake file names.
You can also compare a downloaded file with the code (SHA-256, SHA-1 or MD5) that the download page shows.

<div align="center">
<img src="docs/check-download-light.png" width="720" alt="Check a Download in the light theme: a fake Steam link is a THREAT">
</div>

### Quarantine and Scan History

**Move to Quarantine** puts a file into Eagle Eye's own folder under a new name, so it cannot run.
**Restore** puts it back where it was. **Delete Forever** asks first.
**Scan History** keeps your last 100 checks, on your PC only.

### Watch (optional)

The **Watch** tab lets Eagle Eye check new things for you while it runs. Every watch is off until you turn it on.

| Watch | What it does |
|---|---|
| Downloads Watch | When a download finishes, Eagle Eye scans the new file in your Downloads folder and shows a small pop-up with the verdict. |
| USB Drive Check | When you connect a drive, a pop-up asks if Eagle Eye may scan it. Nothing is scanned until you click **Scan Drive**. |
| Copied Link Check | When you copy a web link, Eagle Eye checks the address on your PC (the link is never opened or sent). A green light means all clear; a red or yellow light that blinks means a warning sign. |
| Start with Windows | Starts Eagle Eye next to the clock when you sign in, so the watches keep working after a restart. It asks first and has **Undo**. |

With a watch on, the **X** button keeps Eagle Eye in the notification area, next to the clock. Click the eagle icon
there to open it again; right-click it and choose **Exit** to stop the watches.

### Right-click menu (optional)

Click the **gear**, then **Right-click menu**, to add **Scan with Eagle Eye** to the right-click menu of files and
folders. On Windows 11 it is under **Show more options**. It is off until you turn it on, it is for your Windows
user only, and turning it off removes it.

---

## 🌗 Light, dark and tall screens

Eagle Eye follows your Windows setting for light or dark. To choose yourself, click the **gear**, then **Theme**
(Same as Windows, Dark "Night op", Light "Briefing room"). On a tall (vertical) screen the menu moves to the top.

## 🎃 Holiday costumes

Near a holiday (from one week before to one day after), Agent Talon dresses up: New Year, Valentine's Day,
St. Patrick's Day, Easter, Fourth of July, Halloween, Thanksgiving and Christmas. Only your PC clock is used.
Turn it off in the **gear** menu.

---

## 🔒 Privacy

Short version: **your files never leave your PC.**

- ❌ No account, no ads, no tracking.
- ❌ It never sends a file or a file name, and never your user name or PC name.
- ❌ It never asks for admin rights.
- ❌ Copied Link Check only looks at copied text to see if it is a web link. It never opens, sends or logs the link.
- ✅ **You control the network with one button.** The button at the top left shows **Online** or **Offline**.
  Every new download of Eagle Eye starts **Offline**. Offline, it makes no connections at all.
- ✅ Online, Eagle Eye connects only for these:

| Feature | What is sent |
|---|---|
| Check Online | Only the file's fingerprint (SHA-256 and SHA-1), after you click and confirm a box that shows the exact code. It asks [CIRCL hashlookup](https://hashlookup.circl.lu/) (known safe software) and the [Team Cymru Malware Hash Registry](https://www.team-cymru.com/mhr) (known harmful files, asked through Cloudflare DNS). |
| Check for updates | Nothing. It asks this GitHub page for the newest version number once at start and when you click **Check for Updates**. **Update Now** downloads the new EagleEye.exe and checks it against the checksum on the release page before it uses it. |
| Report a Bug / Request a Feature | Only what you type, plus the program version. You see the full text before you click **Send**. The log is attached only if you tick the box, and you see it first. |

**Logs:** Eagle Eye writes one small log file per day (what it did and every error) and deletes it after 7 days.
The log has no file names, no user name and no PC name, and it stays on your PC. Click the **gear**, then
**Open Logs Folder**, to read it.

---

## 🚀 Get started

1. Open the [**Releases**](../../releases/latest) page and download **`EagleEye.exe`**.
2. Double-click it. You do not need to install anything.

**Updates:** click the **gear**, then **Check for Updates**. When Online, Eagle Eye also checks once when it starts.

**Requirements:** Windows 10 or 11 (64-bit).

### First start: Chrome and Windows warnings

Eagle Eye is a small free program. It does not have a paid certificate, so Chrome and Windows do not know it yet.
They show a warning the first time. The warning does not mean that the file is dangerous.

**Chrome says "EagleEye.exe isn't commonly downloaded"**

1. Open the downloads list (**Ctrl+J**).
2. Click **⋮** (three dots) next to `EagleEye.exe`.
3. Click **Keep**. If Chrome asks again, click **Keep anyway**.

**Windows says "Windows protected your PC"**

1. Click **More info**.
2. Click **Run anyway**.

> Only do this for a copy from the Releases page. Never run a copy from another website.

---

## ⚠️ Good to know

Eagle Eye is a second opinion, not an antivirus. CLEARED means "no warning signs found", not a promise that a file
is safe. Keep your antivirus on. Brand names in the link check belong to their owners; Eagle Eye has no connection
to them.

**Part of the Pixel Posse family.** Other Pixel Posse apps ([Settings Sensei](https://github.com/bronzekneecap70/SettingsSensei),
[Cowboy Cooling](https://github.com/bronzekneecap70/cowboy-cooling)) are not signed either. Eagle Eye knows their
released files by fingerprint, so it shows **Pixel Posse: \<app\> \<version\>** instead of a warning.

## 🛠️ Build it yourself

Windows, .NET 10 SDK, Python 3 with `fonttools`:

```
python assets/fetch_fonts.py
dotnet run --project tests/EagleEye.Core.Tests
dotnet publish src/EagleEye.App -c Release -o out
```

`out/EagleEye.exe` is one portable file. `EagleEye.exe --screenshots <folder>` saves every page at three window
sizes in dark and light. `--holiday=<name>` previews a holiday costume. The pixel art is made by
`assets/make_art.py` (Pillow).

**Credits:** fonts [Oxanium](https://fonts.google.com/specimen/Oxanium),
[Chakra Petch](https://fonts.google.com/specimen/Chakra+Petch) and [Silkscreen](https://fonts.google.com/specimen/Silkscreen),
used under the SIL Open Font License 1.1 (the license texts are built into the program).

<div align="center">

*Not on my watch.* 🦅

</div>

## 💬 A note from the creator

This program is part of the Pixel Posse, a side project I built to make game settings and everyday PC problems easier to figure out.

A heads-up: I don't have the time to learn all of this on my own, so AI helped write the code. If that's not for you, this is your warning.

This is my first time making something like this, so please be careful. Read what the program tells you before you click, and don't push any changes you're unsure about.

If something could be easier, please send a **Request a Feature**. Your idea might help you and a lot of other people too. If something goes wrong, please send a **Report a Bug** so I can track it down and fix it. You'll find both in the gear menu.

Thanks for giving the posse a try!
