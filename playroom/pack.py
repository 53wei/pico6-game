"""Package the two Unity WebGL builds with a shared, local-only launcher."""
import argparse
import os
import shutil
import subprocess
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent
BACK = """
<a id="home" href="../index.html" style="position:fixed;top:9px;left:50%;transform:translateX(-50%);color:#fff4d7;background:#112d38e6;border-radius:24px;text-decoration:none;padding:8px 15px;font:600 14px sans-serif;z-index:20">‹ 返回大厅</a>
<script>
document.addEventListener("pointerlockchange",()=>{
  document.getElementById("home").hidden=!!document.pointerLockElement;
});
</script>
"""


def game(src, out, name):
    (out / "Build").mkdir(parents=True, exist_ok=True)
    html = (src / "index.html").read_text(encoding="utf-8")
    if 'id="home"' in html or html.count("</body>") != 1:
        raise ValueError("Expected an original Unity WebXR index.html")
    (out / "index.html").write_text(html.replace("</body>", BACK + "</body>"), encoding="utf-8")
    shutil.copyfile(src / "sunxr.js", out / "sunxr.js")
    for suffix in (".loader.js", ".framework.js", ".wasm", ".data"):
        file = Path("Build") / (name + suffix)
        if file.as_posix() not in html:
            raise ValueError(f"Launcher does not reference {file}")
        shutil.copyfile(src / file, out / file)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--island", required=True, type=Path)
    parser.add_argument("--campus", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--web-only", action="store_true")
    args = parser.parse_args()
    dest = args.output.resolve()
    if dest.exists() and any(dest.iterdir()):
        raise ValueError("Choose an empty output folder")
    dest.mkdir(parents=True, exist_ok=True)
    game(args.island, dest / "isle", "TinyAlpineIsle-WebXR")
    game(args.campus, dest / "campus", "WebXR")
    shutil.copyfile(REPO / "tiny-alpine-isle/Docs/Journey.png", dest / "isle.png")
    shutil.copyfile(REPO / "sunshine-escape/Assets/Sun/Resources/Negative.jpg", dest / "campus.jpg")
    shutil.copyfile(REPO / "tiny-alpine-isle/Font-License.txt", dest / "Font-License.txt")
    for name in ("index.html", "README.md"):
        shutil.copyfile(HERE / name, dest / name)
    if not args.web_only:
        csc = Path(os.environ["SystemRoot"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
        subprocess.run([str(csc), "/nologo", "/target:exe", "/codepage:65001",
                        "/out:" + str(dest / "Playroom.exe"), str(HERE / "Playroom.cs")], check=True)
    print("Playroom ready:", dest)


if __name__ == "__main__":
    main()
