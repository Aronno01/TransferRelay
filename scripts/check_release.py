"""Check the README against the actual portable ZIP, without running its contents."""
import hashlib
from html.parser import HTMLParser
from pathlib import Path, PurePosixPath
import sys
from zipfile import ZipFile

RELEASES = "https://github.com/Aronno01/TransferRelay/releases/download"


class Links(HTMLParser):
    def __init__(self):
        super().__init__()
        self.current = None
        self.buttons = []

    def handle_starttag(self, tag, attrs):
        attributes = dict(attrs)
        if tag == "a":
            self.current = attributes.get("href")
        if tag == "img" and attributes.get("src") == "assets/branding/download-windows.svg":
            self.buttons.append(self.current)

    def handle_endtag(self, tag):
        if tag == "a":
            self.current = None


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def check(folder, tag):
    filename = f"TransferRelay-{tag.removeprefix('v')}-win-x64.zip"
    url = f"{RELEASES}/{tag}/{filename}"
    readme = Path("README.md").read_text(encoding="utf-8")
    links = Links()
    links.feed(readme)
    require(links.buttons == [url], f"Windows button must point to {url}")
    require(f"]({url})" in readme, "Quick start must link to the same ZIP")
    require(f'href="{RELEASES}/{tag}/SHA256SUMS.txt"' in readme, "Update the checksum link")

    lines = (folder / "SHA256SUMS.txt").read_text().splitlines()
    with (folder / filename).open("rb") as package:
        digest = hashlib.file_digest(package, "sha256").hexdigest()
    require(f"{digest}  {filename}" in lines, "Windows ZIP checksum mismatch")
    with ZipFile(folder / filename) as archive:
        names = archive.namelist()
        require(len(names) == len(set(names)), "Duplicate archive entries")
        for name in names:
            path = PurePosixPath(name)
            require("\\" not in name and ".." not in path.parts and ":" not in name,
                    f"Unsafe ZIP entry: {name}")
            require(name == "TransferRelay.exe" or name.startswith("Documentation/"),
                    f"Unexpected top-level entry: {name}")
        for name in ["TransferRelay.exe", "Documentation/README.md", "Documentation/LICENSE"]:
            require(name in names and archive.getinfo(name).file_size > 0, f"Missing or empty {name}")
        with archive.open("TransferRelay.exe") as exe:
            require(exe.read(2) == b"MZ", "Invalid launcher")
        require(archive.testzip() is None, "Archive integrity error")
    print(f"Verified {tag} README links, SHA-256, portable ZIP layout and archive integrity.")


if __name__ == "__main__":
    check(Path(sys.argv[1]), sys.argv[2])
