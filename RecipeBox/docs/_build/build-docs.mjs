// Builds RecipeBox/docs/RecipeBox-Code-Walkthrough.{docx,txt} from content.mjs.
// The PDF is produced from the .docx by export-pdf.ps1 (Microsoft Word), which also refreshes the TOC.
//
//   cd RecipeBox/docs/_build && npm install && node build-docs.mjs && pwsh ./export-pdf.ps1

import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";
import {
  AlignmentType, BorderStyle, Document, Footer, Header, HeadingLevel, LevelFormat, Packer, PageBreak,
  PageNumber, Paragraph, ShadingType, Table, TableCell, TableOfContents, TableRow, TextRun, WidthType,
} from "docx";
import { buildContent, meta } from "./content.mjs";

const here = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(here, "..", "..");            // the RecipeBox folder
const OUT_DIR = path.resolve(here, "..");               // RecipeBox/docs
const BASENAME = "RecipeBox-Code-Walkthrough";

// ---- Excerpts ---------------------------------------------------------------------------------
// ex(file, from, to): lines from the first line containing `from` through the first later line that
//   contains `to`.  `to` prefixes:  "=" exact line match (after trimEnd)   "<" stop *before* that line.
// Throws when an anchor is missing, so the document cannot drift from the code unnoticed.
function ex(file, from, to) {
  const full = path.join(ROOT, file);
  const lines = fs.readFileSync(full, "utf8").replace(/^﻿/, "").split(/\r?\n/);
  const start = lines.findIndex((l) => l.includes(from));
  if (start < 0) throw new Error(`Anchor not found in ${file}: from "${from}"`);

  let end = lines.length - 1;
  if (to !== undefined) {
    let idx;
    if (to.startsWith("=")) {
      const want = to.slice(1);
      idx = lines.findIndex((l, i) => i > start && l.trimEnd() === want);
    } else if (to.startsWith("<")) {
      const want = to.slice(1);
      idx = lines.findIndex((l, i) => i > start && l.includes(want));
      if (idx >= 0) idx -= 1;
    } else {
      idx = lines.findIndex((l, i) => i >= start && l.includes(to));
    }
    if (idx < 0) throw new Error(`Anchor not found in ${file}: to "${to}" (after line ${start + 1})`);
    end = idx;
  }

  let slice = lines.slice(start, end + 1);
  while (slice.length && slice[slice.length - 1].trim() === "") { slice.pop(); end--; }
  const indent = Math.min(...slice.filter((l) => l.trim()).map((l) => l.match(/^ */)[0].length));
  slice = slice.map((l) => l.slice(indent));
  return { type: "code", file, startLine: start + 1, endLine: end + 1, code: slice.join("\n") };
}

const migrationsDir = path.join(ROOT, "src/RecipeBox.Web/Data/Migrations");
const migration = fs.readdirSync(migrationsDir).find((f) => /_InitialCreate\.cs$/.test(f));
const blocks = buildContent(ex, `src/RecipeBox.Web/Data/Migrations/${migration}`);

const captionOf = (b) =>
  b.caption ?? `${b.file}  ·  ${b.startLine === b.endLine ? `line ${b.startLine}` : `lines ${b.startLine}–${b.endLine}`}`;

// ---- Inline markup: `code` and **bold** --------------------------------------------------------
function parseInline(text) {
  const parts = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`)/g;
  let last = 0, m;
  while ((m = re.exec(text))) {
    if (m.index > last) parts.push({ t: text.slice(last, m.index) });
    const tok = m[0];
    if (tok.startsWith("**")) parts.push({ t: tok.slice(2, -2), bold: true });
    else parts.push({ t: tok.slice(1, -1), code: true });
    last = m.index + tok.length;
  }
  if (last < text.length) parts.push({ t: text.slice(last) });
  return parts;
}

// ==== DOCX ======================================================================================
const FONT = "Calibri";
const MONO = "Consolas";
const ACCENT = "C2410C";
const INK = "1F2937";
const PAGE_W = 9360; // 6.5" content width in DXA (Letter, 1" margins)

const runs = (text, base = {}) =>
  parseInline(text).map((p) =>
    new TextRun({
      text: p.t,
      bold: p.bold || base.bold,
      italics: base.italics,
      color: p.code ? "9A3412" : base.color,
      font: p.code ? MONO : base.font ?? FONT,
      size: p.code ? (base.size ?? 22) - 2 : base.size,
    }));

const thin = { style: BorderStyle.SINGLE, size: 4, color: "D1D5DB" };

function docxBlocks() {
  const out = [];
  let firstH1 = true;
  for (const b of blocks) {
    switch (b.type) {
      case "h1":
        out.push(new Paragraph({ heading: HeadingLevel.HEADING_1, pageBreakBefore: !firstH1, children: runs(b.text) }));
        firstH1 = false;
        break;
      case "h2": out.push(new Paragraph({ heading: HeadingLevel.HEADING_2, children: runs(b.text) })); break;
      case "h3": out.push(new Paragraph({ heading: HeadingLevel.HEADING_3, children: runs(b.text) })); break;
      case "p": out.push(new Paragraph({ children: runs(b.text), spacing: { after: 140 } })); break;
      case "note":
        out.push(new Paragraph({ children: runs(b.text, { italics: true, color: "4B5563" }), spacing: { after: 140 } }));
        break;
      case "bullets":
        for (const item of b.items) {
          out.push(new Paragraph({ numbering: { reference: "bullets", level: 0 }, children: runs(item), spacing: { after: 80 } }));
        }
        out.push(new Paragraph({ children: [], spacing: { after: 60 } }));
        break;
      case "new":
        out.push(new Paragraph({
          shading: { type: ShadingType.CLEAR, fill: "FFF1E8", color: "auto" },
          border: { left: { style: BorderStyle.SINGLE, size: 24, color: ACCENT, space: 6 } },
          spacing: { before: 60, after: 160 },
          indent: { left: 120, right: 120 },
          keepLines: true,
          children: [
            new TextRun({ text: `NEW · ${b.label}   `, bold: true, color: ACCENT, font: FONT, size: 20 }),
            ...runs(b.text, { size: 20 }),
          ],
        }));
        break;
      case "code": {
        out.push(new Paragraph({
          keepNext: true,
          spacing: { before: 120, after: 40 },
          children: [new TextRun({ text: captionOf(b), font: MONO, size: 16, bold: true, color: "6B7280" })],
        }));
        const lines = b.code.split("\n");
        lines.forEach((line, i) => {
          out.push(new Paragraph({
            shading: { type: ShadingType.CLEAR, fill: "F3F4F6", color: "auto" },
            border: { left: { style: BorderStyle.SINGLE, size: 12, color: "9CA3AF", space: 6 } },
            indent: { left: 480, hanging: 360 },   // wrapped continuation lines are indented under the code
            spacing: { before: 0, after: i === lines.length - 1 ? 160 : 0, line: 240 },
            keepNext: i < lines.length - 1 && lines.length <= 30,
            children: [new TextRun({ text: line.length ? line : " ", font: MONO, size: 16, color: "111827" })],
          }));
        });
        break;
      }
      case "table": {
        const cell = (text, header, w) => new TableCell({
          width: { size: w, type: WidthType.DXA },
          shading: header ? { type: ShadingType.CLEAR, fill: "FFEDD5", color: "auto" } : undefined,
          margins: { top: 60, bottom: 60, left: 100, right: 100 },
          borders: { top: thin, bottom: thin, left: thin, right: thin },
          children: [new Paragraph({ children: runs(text, { bold: header, size: 19 }) })],
        });
        out.push(new Table({
          width: { size: PAGE_W, type: WidthType.DXA },
          columnWidths: b.widths,
          rows: [
            new TableRow({ tableHeader: true, children: b.head.map((h, i) => cell(h, true, b.widths[i])) }),
            ...b.rows.map((r) => new TableRow({ cantSplit: true, children: r.map((c, i) => cell(c, false, b.widths[i])) })),
          ],
        }));
        out.push(new Paragraph({ children: [], spacing: { after: 120 } }));
        break;
      }
      default: throw new Error(`Unknown block type ${b.type}`);
    }
  }
  return out;
}

const today = new Date().toISOString().slice(0, 10);

const doc = new Document({
  creator: "RecipeBox docs build",
  title: meta.title,
  description: meta.subtitle,
  styles: {
    default: { document: { run: { font: FONT, size: 22, color: INK } } },
    paragraphStyles: [
      { id: "Title", name: "Title", basedOn: "Normal", run: { font: FONT, size: 52, bold: true, color: INK },
        paragraph: { spacing: { before: 0, after: 200 }, keepNext: true } },
      { id: "Heading1", name: "Heading 1", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { font: FONT, size: 34, bold: true, color: ACCENT },
        paragraph: { spacing: { before: 120, after: 200 }, keepNext: true, outlineLevel: 0 } },
      { id: "Heading2", name: "Heading 2", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { font: FONT, size: 27, bold: true, color: INK },
        paragraph: { spacing: { before: 300, after: 120 }, keepNext: true, outlineLevel: 1 } },
      { id: "Heading3", name: "Heading 3", basedOn: "Normal", next: "Normal", quickFormat: true,
        run: { font: FONT, size: 23, bold: true, color: "374151" },
        paragraph: { spacing: { before: 220, after: 80 }, keepNext: true, outlineLevel: 2 } },
    ],
  },
  numbering: {
    config: [{
      reference: "bullets",
      levels: [{ level: 0, format: LevelFormat.BULLET, text: "•", alignment: AlignmentType.LEFT,
        style: { paragraph: { indent: { left: 540, hanging: 270 } } } }],
    }],
  },
  sections: [
    {
      properties: { page: { size: { width: 12240, height: 15840 }, margin: { top: 1440, bottom: 1440, left: 1440, right: 1440 } } },
      children: [
        new Paragraph({ spacing: { before: 2400 }, children: [] }),
        new Paragraph({ heading: HeadingLevel.TITLE, children: [new TextRun({ text: meta.title })] }),
        new Paragraph({ spacing: { after: 400 }, children: [new TextRun({ text: meta.subtitle, size: 26, color: ACCENT, bold: true })] }),
        new Paragraph({ spacing: { after: 200 }, children: runs(meta.audience, { size: 22, color: "4B5563" }) }),
        new Paragraph({ children: [new TextRun({ text: `Generated ${today} from the source in RecipeBox/ (github.com/cursorcanis/_DOT_NET_apps).`, size: 20, color: "6B7280" })] }),
        new Paragraph({ children: [new PageBreak()] }),
        new Paragraph({ spacing: { after: 200 }, children: [new TextRun({ text: "Contents", bold: true, size: 34, color: ACCENT })] }), // not a heading, so it stays out of the TOC
        new TableOfContents("Contents", { hyperlink: true, headingStyleRange: "1-2" }),
      ],
    },
    {
      properties: { page: { size: { width: 12240, height: 15840 }, margin: { top: 1440, bottom: 1440, left: 1440, right: 1440 } } },
      headers: { default: new Header({ children: [new Paragraph({ alignment: AlignmentType.RIGHT,
        children: [new TextRun({ text: "RecipeBox — Code Walkthrough", size: 16, color: "9CA3AF" })] })] }) },
      footers: { default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER,
        children: [new TextRun({ children: [PageNumber.CURRENT], size: 18, color: "6B7280" })] })] }) },
      children: docxBlocks(),
    },
  ],
});

const docxPath = path.join(OUT_DIR, `${BASENAME}.docx`);
fs.writeFileSync(docxPath, await Packer.toBuffer(doc));

// ==== TXT =======================================================================================
const WIDTH = 100;
const plain = (t) => t.replace(/\*\*([^*]+)\*\*/g, "$1");

function wrap(text, width, first = "", rest = first) {
  const words = plain(text).split(/\s+/).filter(Boolean);
  const lines = [];
  let cur = first;
  for (const w of words) {
    const prefix = lines.length ? rest : first;
    if (cur.length > prefix.length && cur.length + 1 + w.length > width) {
      lines.push(cur);
      cur = rest + w;
    } else {
      cur += (cur.length > prefix.length ? " " : "") + w;
    }
  }
  if (cur.trim()) lines.push(cur);
  return lines;
}

function txtTable(b) {
  const total = WIDTH - 1 - 3 * (b.head.length - 1);
  const sum = b.widths.reduce((a, c) => a + c, 0);
  const cols = b.widths.map((w) => Math.max(8, Math.floor((w / sum) * total)));
  const row = (cells) => {
    const wrapped = cells.map((c, i) => wrap(c, cols[i]));
    const h = Math.max(...wrapped.map((w) => w.length));
    const out = [];
    for (let k = 0; k < h; k++) out.push(wrapped.map((w, i) => (w[k] ?? "").padEnd(cols[i])).join(" | ").trimEnd());
    return out;
  };
  const sep = cols.map((c) => "-".repeat(c)).join("-+-");
  return [...row(b.head), sep, ...b.rows.flatMap((r) => [...row(r)])];
}

const txt = [];
txt.push(meta.title.toUpperCase(), "=".repeat(meta.title.length), "", ...wrap(meta.subtitle, WIDTH), "", ...wrap(meta.audience, WIDTH),
  `Generated ${today} from the source in RecipeBox/.`, "");
txt.push("CONTENTS", "--------");
for (const b of blocks) if (b.type === "h1") txt.push("  " + plain(b.text));
txt.push("");

for (const b of blocks) {
  switch (b.type) {
    case "h1": txt.push("", "", "#".repeat(WIDTH), plain(b.text).toUpperCase(), "#".repeat(WIDTH), ""); break;
    case "h2": txt.push("", plain(b.text), "=".repeat(plain(b.text).length), ""); break;
    case "h3": txt.push("", plain(b.text), "-".repeat(plain(b.text).length), ""); break;
    case "p": txt.push(...wrap(b.text, WIDTH), ""); break;
    case "note": txt.push(...wrap("Note: " + b.text, WIDTH), ""); break;
    case "bullets": for (const i of b.items) txt.push(...wrap(i, WIDTH, "  - ", "    ")); txt.push(""); break;
    case "new": txt.push(...wrap(`[NEW · ${b.label}] ${b.text}`, WIDTH, "  >> ", "     "), ""); break;
    case "code": {
      txt.push(`  ┌─ ${captionOf(b)}`);
      const n0 = b.startLine ?? null;
      b.code.split("\n").forEach((l, i) => txt.push(n0 ? `  │ ${String(n0 + i).padStart(4)}  ${l}` : `  │ ${l}`));
      txt.push("  └─", "");
      break;
    }
    case "table": txt.push(...txtTable(b), ""); break;
  }
}
const txtPath = path.join(OUT_DIR, `${BASENAME}.txt`);
fs.writeFileSync(txtPath, txt.join("\r\n"), "utf8");

const codeBlocks = blocks.filter((b) => b.type === "code").length;
const features = blocks.filter((b) => b.type === "new").length;
console.log(`OK  ${codeBlocks} code blocks, ${features} NEW callouts`);
console.log(`    ${docxPath}`);
console.log(`    ${txtPath}`);
