"""Writes the tables of docs/motion.md from docs/motion.json: python -X utf8 docs/motion.py [--check] <folder of busy-garden>"""
import json
import pathlib
import re
import sys

here = pathlib.Path(__file__).parent
garden = pathlib.Path(sys.argv[-1]) / "data"
read = lambda file: json.loads(file.read_text("utf8"))
data, known, common = read(here / "motion.json"), read(garden / "timings.json"), read(garden / "motion.json")
times = known | data["timings"]
for hero in data["heroes"]:
    code, states = hero["code"], set(hero["states"])
    left = {state for row in hero["transitions"] for state in row["from"]}
    assert left == states, f"{code}: no way out of {states - left}"
    pairs = [(state, row["cause"], row["event"]) for row in hero["transitions"] for state in row["from"]]
    assert len(pairs) == len(set(pairs)), f"{code}: one event leads to two places"
    for row in hero["transitions"]:
        assert row["to"] in states and row["cause"] in "WUTHS" and row["view"] and row["still"], row["id"]
        assert row["timing"] is None or row["timing"] in times, f"{row['id']}: no time {row['timing']}"

quote = lambda text: f"`{text}`" if text else "–"
out = ["## Новые времена", "Их нужно добавить в `data/timings.json` Делового сада. Плавностей `in-quad` (t²) и `in-expo` ((2⁷ᵗ − 1) / 127) в движке ещё нет.", "", "| Имя | Секунды | Плавность | Что |", "| --- | --- | --- | --- |"]
out += [f"| `{name}` | {t['seconds']} | {t['ease']} | {t['note']} |" for name, t in data["timings"].items()]
out += ["", "## `IH` – герой в каждом значке", "Таблица общая, из Делового сада. Ягода превращается в главную часть рисунка:", "", "| Значок | Ягода становится |", "| --- | --- |"]
out += [f"| `{icon}` | {what} |" for icon, what in data["icons"].items()]
out += ["", "## `SG` – фонарик в шапке, меню и на страницах", "Таблица общая. По очереди: " + ", ".join(turn[0].lower() + turn[1:] for turn in data["turns"]) + "."]
for hero in data["heroes"]:
    out += ["", f"## `{hero['code']}` – {hero['name']}", f"{hero['where']}.", "", "Состояния: " + ", ".join(map(quote, hero["states"])) + ".", "",
            "| № | Откуда → куда | Причина | Вид | Время | Без анимации |", "| --- | --- | --- | --- | --- | --- |"]
    out += [f"| {r['id']} | {', '.join(map(quote, r['from']))} → {quote(r['to'])} | `{r['cause']} {r['event']}` | {r['view']} | {quote(r['timing'])} | {r['still']} |" for r in hero["transitions"]]
page = here / "motion.md"
text = page.read_text("utf8")
new = re.sub(r"(<!-- tables -->\n).*(<!-- /tables -->)", lambda m: m[1] + "\n".join(out) + "\n" + m[2], text, flags=re.S)
if "--check" in sys.argv:
    assert text == new, "docs/motion.md is old: run docs/motion.py"
    source = (here / "mockup/app.src.html").read_text("utf8")
    for word in ("transition:", "animation:", "@keyframes", ".animate("):
        assert word not in source, f"app.src.html: {word} moves something past the tables"
else:
    page.write_text(new, "utf8", newline="\n")
print("rows:", sum(len(hero["transitions"]) for hero in data["heroes"]), "and common:", sum(len({r['id'] for r in hero['transitions']}) for hero in common))
