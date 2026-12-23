"""Puts the data and the font of Busy Garden into the pages: python -X utf8 build.py <folder of busy-garden>"""
import base64
import pathlib
import sys

here = pathlib.Path(__file__).parent
data = pathlib.Path(sys.argv[1]) / "data"
font = "data:font/ttf;base64," + base64.b64encode((data / "fonts/Onest.ttf").read_bytes()).decode()
marks = {"/*MOTION*/": (here.parent / "motion.json").read_text(encoding="utf8"), "/*FONT*/": font, "/*DATA*/": (data / "data.js").read_text(encoding="utf8"), "/*RAYS*/": (data / "rays.js").read_text(encoding="utf8")}
for name in ("index", "app"):
    page = (here / f"{name}.src.html").read_text(encoding="utf8")
    for mark, text in marks.items():
        assert page.count(mark) == (mark != "/*MOTION*/" or name == "app"), mark
        page = page.replace(mark, text)
    (here / f"{name}.html").write_text(page, encoding="utf8", newline="\n")
