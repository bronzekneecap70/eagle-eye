"""Refresh src/EagleEye.Core/Data/family-apps.json from the public GitHub releases of the Pixel Posse apps.

GitHub lists a SHA-256 digest for every release file, so nothing is downloaded.
Usage: python tools/update_family_list.py <github owner>   (needs the gh command, signed in)
"""
import json
import pathlib
import subprocess
import sys

# Public app repos and the name Eagle Eye shows. Add an app here when it has its first public release.
APPS = {
    "SettingsSensei": "Settings Sensei",
    "cowboy-cooling": "Cowboy Cooling",
}

OUT = pathlib.Path(__file__).resolve().parent.parent / "src" / "EagleEye.Core" / "Data" / "family-apps.json"


def releases(owner: str, repo: str) -> list:
    text = subprocess.run(["gh", "api", f"repos/{owner}/{repo}/releases?per_page=100"],
                          check=True, capture_output=True, text=True).stdout
    return json.loads(text)


def main() -> None:
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    owner = sys.argv[1]
    builds = []
    for repo, app in APPS.items():
        for release in releases(owner, repo):
            if release.get("draft"):
                continue
            version = release["tag_name"].lstrip("v")
            for asset in release.get("assets", []):
                digest = asset.get("digest") or ""
                if asset["name"].endswith(".sha256") or not digest.startswith("sha256:"):
                    continue
                builds.append({"app": app, "version": version, "file": asset["name"], "sha256": digest[7:].lower()})
    builds.sort(key=lambda b: (b["app"], b["version"], b["file"]))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    OUT.write_text(json.dumps({"builds": builds}, indent=2) + "\n", encoding="utf-8", newline="\n")
    print(f"{len(builds)} builds -> {OUT.name}")


if __name__ == "__main__":
    main()
