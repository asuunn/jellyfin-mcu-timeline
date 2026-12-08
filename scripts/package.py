"""Zips the built plugin and adds the release to manifest.json."""
import datetime, hashlib, json, os, pathlib, zipfile

version = os.environ["VERSION"]
repo = os.environ["GITHUB_REPOSITORY"]
abi = "12.4.0.0"
now = datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")

meta = json.loads(pathlib.Path("meta.json").read_text())
meta.update(version=version, targetAbi=abi, timestamp=now, autoUpdate=True)

pathlib.Path("dist").mkdir(exist_ok=True)
name = f"mcu-timeline_{version}.zip"
with zipfile.ZipFile(f"dist/{name}", "w") as z:
    z.write("bin/Jellyfin.Plugin.McuTimeline.dll", "Jellyfin.Plugin.McuTimeline.dll")
    z.write("image.png", "image.png")
    z.writestr("meta.json", json.dumps(meta, indent=2))

path = pathlib.Path("manifest.json")
old = json.loads(path.read_text())[0]["versions"] if path.exists() else []
entry = {key: meta[key] for key in ("guid", "name", "description", "overview", "owner", "category")}
entry["imageUrl"] = f"https://raw.githubusercontent.com/{repo}/main/image.png"
entry["versions"] = [{
    "version": version,
    "changelog": f"Release {version}",
    "targetAbi": abi,
    "sourceUrl": f"https://github.com/{repo}/releases/download/v{version}/{name}",
    "checksum": hashlib.md5(pathlib.Path(f"dist/{name}").read_bytes()).hexdigest(),
    "timestamp": now,
}] + [v for v in old if v["version"] != version]
path.write_text(json.dumps([entry], indent=2) + "\n")
