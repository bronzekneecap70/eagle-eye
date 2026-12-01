<p align="center"><img src="assets/icon.png" width="128" alt="Eagle Eye icon"></p>

# Eagle Eye

**Check first. Open second.** Eagle Eye checks a file, or a download link, for signs of harm before you open it.
Agent Talon, a bald eagle in a black suit, does the checking. Your files never leave your PC.

> Test build. Not released yet.

## What it checks

**Scan a File**: drop a file on the window, or choose one. Drop a folder (or click Scan a Folder) to check up to
500 files at once, for example your Downloads folder; only the problem files are listed.

| Check | What it looks for |
|---|---|
| Antivirus | Asks the antivirus that Windows already has (Microsoft Defender, or another one through the Windows scan interface). Nothing is removed. |
| File type | A program in disguise: a file named `.pdf` or `.jpg` that is really a program. |
| File name | Name tricks: `photo.jpg.exe`, hidden endings, invisible letters that flip the name. |
| Maker | The digital signature: who made the file, and whether it was changed after signing. Checked offline. Pixel Posse apps are not signed; Eagle Eye knows their released files by fingerprint (`src/EagleEye.Core/Data/family-apps.json`, refreshed with `tools/update_family_list.py`). |
| Came from | The website Windows noted when the file was downloaded. |
| Inside | For zip files: programs, password locks and name tricks inside. Nothing is unpacked. |

The answer is one word, **CLEARED**, **SUSPECT**, **THREAT** or **NOT CHECKED**, with one line that says why.
"Show Details" lists every check.

**Check a Download**: paste a link before you click it. Eagle Eye reads the link only (it never opens it) and
looks for fake store names, hidden addresses, look-alike letters, short links and fake file names
(rules in `src/EagleEye.Core/Data/link-rules.json`). You can also
compare a downloaded file with the code (SHA-256, SHA-1 or MD5) that the download page lists.

**Quarantine**: moves a file into Eagle Eye's own folder under a new name, so it cannot run. Restore puts it back.

**Scan History**: your last 100 checks, on this PC only.

**Right-click menu** (optional, off by default): gear menu > Right-click menu adds "Scan with Eagle Eye" to the
right-click menu of files and folders (on Windows 11 under "Show more options"). It is two keys under
`HKEY_CURRENT_USER\Software\Classes`, for your user only; turning it off removes them. A second start hands its
file to the Eagle Eye that is already open.

## Privacy

- Eagle Eye starts **Offline** and makes no connections until you switch it Online.
- **Check Online** sends only the file's fingerprint (a hash), never the file or its name, and only after you
  confirm. It asks [CIRCL hashlookup](https://hashlookup.circl.lu/) (known safe software) and the
  [Team Cymru Malware Hash Registry](https://www.team-cymru.com/mhr) (known harmful files, asked through Cloudflare DNS).
- Report a Bug shows you the full text before you send it. The log is attached only if you tick the box.
- Logs stay on your PC for 7 days and contain no file names, user name or PC name.
- No admin rights, ever.

## Build

Windows, .NET 8 SDK, Python 3 with `fonttools`:

```
python assets/fetch_fonts.py
dotnet run --project tests/EagleEye.Core.Tests
dotnet publish src/EagleEye.App -c Release -o out
```

`out/EagleEye.exe` is one portable file. `EagleEye.exe --screenshots <folder>` saves every page at three window
sizes in dark and light (used by the build). `--holiday=<name>` previews a holiday costume.

The pixel art is made by `assets/make_art.py` (Pillow). Fonts: Oxanium, Chakra Petch and Silkscreen
(SIL Open Font License 1.1), downloaded at build time.

Part of the Pixel Posse family.
