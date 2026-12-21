#!/usr/bin/env python3
"""
Генератор и валидатор сателлитных ресурсов локализации AppResources.*.resx
из модульных JSON-каталогов в tools/l10n/*.json.

Опционально поддерживает --translate-missing через GEMINI_API_KEY из окружения.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import sys
import urllib.error
import urllib.request
import xml.etree.ElementTree as ET
from pathlib import Path
from xml.sax.saxutils import escape

ROOT_DIR = Path(__file__).resolve().parent.parent
L10N_DIR = ROOT_DIR / "tools" / "l10n"
RESX_DIR = ROOT_DIR / "src" / "core" / "obxodka.Client" / "Resources"

SUPPORTED_LANGS = [
    "en", "ru", "pl", "uz", "be", "uk", "kk", "az",
    "es", "de", "fr", "pt", "tr", "ar", "fa", "zh-Hans", "id", "it",
]

PLACEHOLDER_RE = re.compile(r"\{(\d+)(?:[^}]*)\}")

RESX_HEADER = """<?xml version="1.0" encoding="utf-8"?>
<root>
  <xsd:schema id="root" xmlns="" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:msdata="urn:schemas-microsoft-com:xml-msdata">
    <xsd:import namespace="http://www.w3.org/XML/1998/namespace" />
    <xsd:element name="root" msdata:IsDataSet="true">
      <xsd:complexType>
        <xsd:choice maxOccurs="unbounded">
          <xsd:element name="metadata">
            <xsd:complexType>
              <xsd:sequence>
                <xsd:element name="value" type="xsd:string" minOccurs="0" />
              </xsd:sequence>
              <xsd:attribute name="name" use="required" type="xsd:string" />
              <xsd:attribute name="type" type="xsd:string" />
              <xsd:attribute name="mimetype" type="xsd:string" />
              <xsd:attribute ref="xml:space" />
            </xsd:complexType>
          </xsd:element>
          <xsd:element name="assembly">
            <xsd:complexType>
              <xsd:attribute name="alias" type="xsd:string" />
              <xsd:attribute name="name" type="xsd:string" />
            </xsd:complexType>
          </xsd:element>
          <xsd:element name="data">
            <xsd:complexType>
              <xsd:sequence>
                <xsd:element name="value" type="xsd:string" minOccurs="0" msdata:Ordinal="1" />
                <xsd:element name="comment" type="xsd:string" minOccurs="0" msdata:Ordinal="2" />
              </xsd:sequence>
              <xsd:attribute name="name" type="xsd:string" use="required" msdata:Ordinal="1" />
              <xsd:attribute name="type" type="xsd:string" msdata:Ordinal="3" />
              <xsd:attribute name="mimetype" type="xsd:string" msdata:Ordinal="4" />
              <xsd:attribute ref="xml:space" />
            </xsd:complexType>
          </xsd:element>
          <xsd:element name="resheader">
            <xsd:complexType>
              <xsd:sequence>
                <xsd:element name="value" type="xsd:string" minOccurs="0" msdata:Ordinal="1" />
              </xsd:sequence>
              <xsd:attribute name="name" type="xsd:string" use="required" />
            </xsd:complexType>
          </xsd:element>
        </xsd:choice>
      </xsd:complexType>
    </xsd:element>
  </xsd:schema>
  <resheader name="resmimetype">
    <value>text/microsoft-resx</value>
  </resheader>
  <resheader name="version">
    <value>2.0</value>
  </resheader>
  <resheader name="reader">
    <value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
  </resheader>
  <resheader name="writer">
    <value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
  </resheader>
"""


def load_catalog() -> dict[str, dict[str, str]]:
    merged: dict[str, dict[str, str]] = {}
    for json_path in sorted(L10N_DIR.glob("*.json")):
        data = json.loads(json_path.read_text(encoding="utf-8"))
        for key, translations in data.items():
            if key in merged:
                raise ValueError(f"Duplicate key {key!r} in {json_path.name}")
            merged[key] = translations
    return merged


def placeholders(text: str) -> set[str]:
    return set(PLACEHOLDER_RE.findall(text))


def translate_missing_with_gemini(catalog: dict[str, dict[str, str]]) -> int:
    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if not api_key:
        print("GEMINI_API_KEY is not set; skipping remote translation.", file=sys.stderr)
        return 0

    updated = 0
    for lang in SUPPORTED_LANGS:
        missing = {
            k: v["en"]
            for k, v in catalog.items()
            if lang not in v and "en" in v
        }
        if not missing:
            continue

        prompt = (
            f"Translate this JSON dictionary of VPN app UI strings from English to language code '{lang}'. "
            "Keep translations concise for mobile/desktop UI buttons and preserve all {0}, {1}, \\n placeholders verbatim. "
            "Return ONLY valid JSON mapping the exact same keys to translated strings.\n\n"
            + json.dumps(missing, ensure_ascii=False, indent=2)
        )
        payload = json.dumps({
            "contents": [{"parts": [{"text": prompt}]}],
            "generationConfig": {"responseMimeType": "application/json"},
        }).encode("utf-8")
        req = urllib.request.Request(
            f"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={api_key}",
            data=payload,
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        try:
            with urllib.request.urlopen(req, timeout=45) as resp:
                body = json.loads(resp.read().decode("utf-8"))
                raw_text = body["candidates"][0]["content"]["parts"][0]["text"]
                translated = json.loads(raw_text)
                for k, val in translated.items():
                    if k in missing and isinstance(val, str) and placeholders(val) == placeholders(missing[k]):
                        catalog[k][lang] = val
                        updated += 1
        except (urllib.error.URLError, KeyError, json.JSONDecodeError) as ex:
            print(f"Warning: translation failed for '{lang}': {ex}", file=sys.stderr)
    return updated


def validate_catalog(catalog: dict[str, dict[str, str]]) -> list[str]:
    errors: list[str] = []
    for key, entries in sorted(catalog.items()):
        if "en" not in entries or not entries["en"]:
            errors.append(f"{key}: missing base 'en' string")
            continue
        expected_ph = placeholders(entries["en"])
        for lang in SUPPORTED_LANGS:
            val = entries.get(lang)
            if not val:
                errors.append(f"{key}: missing language '{lang}'")
            elif placeholders(val) != expected_ph:
                errors.append(f"{key} [{lang}]: placeholder mismatch {placeholders(val)} != {expected_ph}")
    return errors


def write_resx_files(catalog: dict[str, dict[str, str]]) -> None:
    RESX_DIR.mkdir(parents=True, exist_ok=True)
    for lang in SUPPORTED_LANGS:
        filename = "AppResources.resx" if lang == "en" else f"AppResources.{lang}.resx"
        target = RESX_DIR / filename
        lines = [RESX_HEADER]
        for key in sorted(catalog.keys()):
            val = escape(catalog[key][lang])
            lines.append(f'  <data name="{escape(key)}" xml:space="preserve">\n    <value>{val}</value>\n  </data>\n')
        lines.append("</root>\n")
        content = "".join(lines)
        ET.fromstring(content)
        target.write_text(content, encoding="utf-8")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true", help="Validate parity and exit without writing.")
    parser.add_argument("--translate-missing", action="store_true", help="Fill missing entries using GEMINI_API_KEY.")
    args = parser.parse_args()

    catalog = load_catalog()
    if args.translate_missing:
        count = translate_missing_with_gemini(catalog)
        print(f"Translated {count} missing entries.")

    errors = validate_catalog(catalog)
    if errors:
        for err in errors[:30]:
            print(f"ERROR: {err}", file=sys.stderr)
        if len(errors) > 30:
            print(f"... and {len(errors) - 30} more errors", file=sys.stderr)
        return 1

    if not args.check:
        write_resx_files(catalog)
        print(f"Generated {len(SUPPORTED_LANGS)} .resx files ({len(catalog)} keys each) in {RESX_DIR}")
    else:
        print(f"OK: {len(catalog)} keys validated across all {len(SUPPORTED_LANGS)} languages.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
