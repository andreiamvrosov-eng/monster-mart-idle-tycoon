#!/usr/bin/env python3
"""Тексты игры.

Все надписи лежат в таблицах рядом с этим файлом: ключ | ru | en | cs | zh-Hans.
Скрипт проверяет таблицы и собирает из них файлы языков для игры.

  python3 build.py          собрать Resources/Localization/*.txt
  python3 build.py --check  только проверить, что файлы языков соответствуют таблицам
"""
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
OUT = HERE.parent.parent / "UnityProject/Assets/MonsterMart/Resources/Localization"
COLUMNS = ["ru", "en", "cs", "zh-Hans"]
NAMES = {"ru": "русский язык", "en": "английский язык", "cs": "чешский язык", "zh-Hans": "китайский (упрощённый) язык"}
READY = ["ru", "en", "cs"]
HEAD = ("# MONSTER MART — {}.\n# Файл собран из таблиц Tools/Texts — правьте их, а не его: python3 Tools/Texts/build.py\n"
        "# {{0}}, {{1}} — подставляемые значения. \\n — новая строка. <coin>, <crystal>, <box> — иконки, <#RRGGBB>текст</> — цвет.\n")


def read():
    """[(раздел, [(ключ, {язык: текст})])], ошибки."""
    sections, errors, seen = [], [], {}
    for path in sorted(HERE.glob("*.txt")):
        for number, line in enumerate(path.read_text(encoding="utf-8").splitlines(), 1):
            where = f"{path.name}:{number}"
            if not line.strip():
                continue
            if line.startswith("#"):
                sections.append((line[1:].strip(), []))
                continue
            cells = [c.strip() for c in line.split(" | ")]
            if len(cells) < 4 or len(cells) > 1 + len(COLUMNS):
                errors.append(f"{where}: нужно ключ и {len(COLUMNS)} текста, а частей {len(cells)}")
                continue
            key, texts = cells[0], dict(zip(COLUMNS, cells[1:]))
            if key in seen:
                errors.append(f"{where}: ключ {key} уже есть в {seen[key]}")
            seen[key] = where
            marks = {lang: sorted(set(re.findall(r"\{\d+\}|<[a-z]+>", t))) for lang, t in texts.items() if t}
            if len({tuple(m) for m in marks.values()}) > 1:
                errors.append(f"{where}: {key} — подстановки или иконки различаются: {marks}")
            for lang in READY:
                if not texts.get(lang):
                    errors.append(f"{where}: {key} — нет перевода {lang}")
            if not sections:
                sections.append(("", []))
            sections[-1][1].append((key, texts))
    return sections, errors


def render(sections, lang):
    out = [HEAD.format(NAMES[lang])]
    for title, rows in sections:
        lines = [f"{key} = {texts[lang]}" for key, texts in rows if texts.get(lang)]
        if lines:
            out.append((f"# {title}\n" if title else "") + "\n".join(lines) + "\n")
    return "\n".join(out)


def main():
    sections, errors = read()
    for lang in READY:
        text = render(sections, lang)
        path = OUT / f"{lang}.txt"
        if "--check" in sys.argv:
            if not path.exists() or path.read_text(encoding="utf-8") != text:
                errors.append(f"{path.name} не соответствует таблицам: запустите build.py")
        elif not errors:
            path.write_text(text, encoding="utf-8")
    if errors:
        print("\n".join(errors))
        return 1
    count = sum(len(rows) for _, rows in sections)
    print(f"Строк: {count}. Языки: {', '.join(READY)}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
