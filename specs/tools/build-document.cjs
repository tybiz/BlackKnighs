// Buduje dokument do prezentacji z edytowalnych źródeł Markdown i makiet HTML.
// Uruchomienie: node specs/tools/build-document.cjs. Bez zależności zewnętrznych.
const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '..');
const read = name => fs.readFileSync(path.join(root, name), 'utf8');
const esc = text => text.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const targets = { 'README.md': '#top', '01-specyfikacja.md': '#specyfikacja', '02-przeplywy-i-nawigacja.md': '#przeplywy', '03-style-guide.md': '#style-guide', 'wireframes.html': '#makiety', 'diagramy.html': '#przeplywy' };
function inline(text) {
  const fragments = [];
  const save = value => { fragments.push(value); return `\u0000${fragments.length - 1}\u0000`; };
  text = text.replace(/`([^`]+)`/g, (_, value) => save(`<code>${esc(value)}</code>`));
  text = text.replace(/!\[([^\]]*)\]\(([^)]+)\)/g, (_, alt, src) => save(`<figure class="flow"><a href="${esc(src)}" target="_blank" rel="noopener"><img src="${esc(src)}" alt="${esc(alt)}"></a><figcaption>${esc(alt)} · <a href="${esc(src)}" target="_blank" rel="noopener">Otwórz pełny rozmiar ↗</a></figcaption></figure>`));
  text = text.replace(/\[([^\]]+)\]\(([^)]+)\)/g, (_, label, href) => save(`<a href="${esc(targets[href] || href)}">${esc(label)}</a>`));
  text = esc(text).replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
  return text.replace(/\u0000(\d+)\u0000/g, (_, index) => fragments[Number(index)]);
}
function render(markdown, prefix) {
  const lines = markdown.replace(/<details>[\s\S]*?<\/details>/g, '').replace(/\r/g, '').split('\n');
  const out = []; let paragraph = [], list = null, counter = 0;
  const flushParagraph = () => { if (paragraph.length) { const text = paragraph.join(' '); out.push(text.startsWith('![') ? inline(text) : `<p>${inline(text)}</p>`); paragraph = []; } };
  const flushList = () => { if (list) { out.push(`</${list}>`); list = null; } };
  const flush = () => { flushParagraph(); flushList(); };
  const cells = line => line.trim().replace(/^\|/, '').replace(/\|$/, '').split('|').map(c => c.trim());
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];
    if (!line.trim()) { flush(); continue; }
    if (/^Gotowe grafiki można także/.test(line)) continue;
    const heading = line.match(/^(#{1,3})\s+(.+)$/);
    if (heading) { flush(); const level = heading[1].length + 1; out.push(`<h${level} id="${prefix}-${++counter}">${inline(heading[2])}</h${level}>`); continue; }
    if (/^\|/.test(line) && /^\|[\s:|-]+\|\s*$/.test(lines[i + 1] || '')) {
      flush(); const header = cells(line); i++;
      out.push(`<div class="table-wrap"><table><thead><tr>${header.map(c => `<th scope="col">${inline(c)}</th>`).join('')}</tr></thead><tbody>`);
      while (i + 1 < lines.length && /^\|/.test(lines[i + 1])) { const row = cells(lines[++i]); out.push(`<tr>${row.map(c => `<td>${inline(c)}</td>`).join('')}</tr>`); }
      out.push('</tbody></table></div>'); continue;
    }
    const item = line.match(/^(?:(\d+)\.|([-*]))\s+(.+)$/);
    if (item) { flushParagraph(); const type = item[1] ? 'ol' : 'ul'; if (list !== type) { flushList(); out.push(`<${type}>`); list = type; } out.push(`<li>${inline(item[3])}</li>`); continue; }
    paragraph.push(line.trim());
  }
  flush(); return out.join('\n');
}
const spec = render(read('01-specyfikacja.md'), 'spec');
const flows = render(read('02-przeplywy-i-nawigacja.md'), 'flow');
const guide = render(read('03-style-guide.md'), 'style');
const wireframeSource = read('wireframes.html');
const wireframes = [...wireframeSource.matchAll(/<article id="s\d+">[\s\S]*?<\/article>/g)].map(m => m[0]).join('\n');
if ((wireframes.match(/<article /g) || []).length !== 16) throw Error('Makiety muszą obejmować 16 ekranów.');
if ((flows.match(/<figure /g) || []).length !== 6) throw Error('Dokument musi zawierać sześć diagramów.');
const html = `<!doctype html>
<html lang="pl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<meta name="description" content="Dokumentacja projektowa gry Black Knights: wymagania, przepływy użytkownika, nawigacja, makiety, przewodnik stylów.">
<title>Black Knights — dokumentacja projektowa</title>
<style>
:root{--ink:#172b4d;--muted:#526379;--line:#dce3eb;--paper:#fff;--accent:#9c7723;--blue:#245e9e}*{box-sizing:border-box}html{scroll-behavior:smooth;scroll-padding-top:28px}body{margin:0;background:#edf1f5;color:var(--ink);font:16px/1.7 "Segoe UI",Arial,sans-serif}a{color:var(--blue);text-underline-offset:3px}a:hover{color:#143b68}a:focus-visible,button:focus-visible{outline:3px solid #9c7723;outline-offset:4px}.layout{display:grid;grid-template-columns:240px minmax(0,1fr);max-width:1540px;margin:auto}.sidebar{position:sticky;top:0;height:100vh;padding:36px 22px;background:#172b4d;color:white}.brand{display:block;font-size:21px;font-weight:700;line-height:1.2;letter-spacing:.03em}.sidebar small{display:block;margin-top:10px;color:#bac9da}.sidebar nav{display:grid;gap:7px;margin-top:32px}.sidebar nav a{color:#e2eaf4;padding:9px 10px;text-decoration:none;border-radius:5px;font-size:14px}.sidebar nav a:hover{background:#2d4262}.sidebar .helper{margin-top:32px;border-top:1px solid #405573;padding-top:20px;font-size:12px;color:#bac9da}.content{min-width:0;padding:32px}.cover,.chapter{background:var(--paper);padding:44px 48px;margin-bottom:24px;border:1px solid var(--line);border-radius:10px}.cover{border-top:5px solid var(--accent);padding-top:38px}.eyebrow{font-size:12px;text-transform:uppercase;letter-spacing:.15em;font-weight:700;color:#6d603e}.cover h1{font-size:44px;line-height:1.08;letter-spacing:-.025em;margin:14px 0 16px}.subtitle{font-size:22px;color:var(--muted);margin:0 0 26px}.cover .lead{max-width:780px}.metadata{display:flex;flex-wrap:wrap;gap:12px 24px;border-top:1px solid var(--line);padding-top:18px;margin-top:24px;font-size:13px;color:var(--muted)}.actions{display:flex;flex-wrap:wrap;gap:10px;margin:24px 0 0}.actions a,.actions button{font:inherit;font-size:14px;border:1px solid #bccbda;border-radius:5px;background:#fff;color:var(--ink);padding:8px 14px;text-decoration:none;cursor:pointer}.actions .primary{background:var(--ink);color:#fff;border-color:var(--ink)}h2{font-size:29px;line-height:1.25;margin:0 0 24px}h3{font-size:21px;line-height:1.35;margin:32px 0 12px}h4{font-size:17px;line-height:1.4;margin:25px 0 10px}p{margin:12px 0}code{font:13px/1.6 Consolas,monospace;background:#edf2f7;padding:2px 5px;border-radius:3px;overflow-wrap:anywhere}li{margin:9px 0}ol,ul{padding-left:24px}.table-wrap{width:100%;overflow-x:auto;margin:18px 0 22px}table{border-collapse:collapse;width:100%;font-size:14px;line-height:1.55}th{background:#edf2f7;text-align:left;font-weight:650}th,td{border:1px solid var(--line);padding:10px 12px;vertical-align:top}tbody tr:nth-child(even){background:#fafbfd}.contents-list{display:grid;gap:0;margin:20px 0}.contents-list a{display:flex;gap:18px;align-items:baseline;justify-content:space-between;border-bottom:1px solid var(--line);padding:13px 0;text-decoration:none;font-weight:600}.contents-list span{font-size:13px;color:var(--muted);font-weight:400}.flow{margin:22px 0 16px;padding:14px;border:1px solid var(--line);border-radius:6px;background:#fff}.flow img{display:block;width:100%;height:auto;max-height:1150px;object-fit:contain}.flow figcaption{font-size:12px;color:var(--muted);text-align:center;padding-top:10px}.wireframes{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:18px;margin-top:24px}.wireframes article{border:1px solid var(--line);border-radius:5px;padding:14px;scroll-margin-top:20px}.wireframes article h2{font-size:16px;margin:0 0 10px}.wireframes article p{font-size:13px;line-height:1.55;color:var(--muted);margin:10px 0 0}.wireframes svg{display:block;width:100%;height:auto;background:#fafafa;border:1px solid #777}.wireframes svg text{font:12px system-ui,sans-serif;fill:#222}.wireframes svg .title{font-size:22px;font-weight:700}.wireframes svg .small{font-size:10px}.wireframes svg rect{fill:#e7e7e7;stroke:#777;stroke-width:1}.wireframes svg .button{fill:#ccc;stroke:#444}.wireframes svg .field{fill:#fff}.wireframes svg .selected{fill:#ddd;stroke:#111;stroke-width:2}.wireframes svg .shade{fill:#ddd;stroke:none}.wireframes svg .line{stroke:#999}.wireframes svg .hidden{fill:#bbb;stroke:#666}.footnote{font-size:13px;color:var(--muted)}footer{text-align:center;padding:12px 0 30px;font-size:12px;color:var(--muted)}
@media(max-width:1100px){.layout{grid-template-columns:195px minmax(0,1fr)}.sidebar{padding:26px 14px}.content{padding:20px}.cover,.chapter{padding:32px}.wireframes{grid-template-columns:1fr}}@media(max-width:760px){.layout{display:block}.sidebar{position:static;height:auto;padding:20px}.sidebar nav{display:flex;flex-wrap:wrap;gap:3px;margin-top:14px}.sidebar .helper{display:none}.content{padding:12px}.cover,.chapter{padding:24px 18px}.cover h1{font-size:36px}.contents-list a{display:block}.contents-list span{display:block;margin-top:4px}table{font-size:12px}th,td{padding:8px}}
@media print{@page{size:A4;margin:16mm 14mm}html{scroll-behavior:auto}body{background:white;color:#172b4d;font-size:10pt;line-height:1.45}.layout{display:block;max-width:none}.sidebar,.actions,.screen-only,footer{display:none!important}.content{padding:0}.cover,.chapter{border:0;border-radius:0;padding:0;margin:0}.cover{padding:12mm 0;break-after:page}.cover h1{font-size:36pt}.subtitle{font-size:18pt}.chapter{break-before:page}h2{font-size:21pt;margin-bottom:7mm}h3{font-size:14pt;margin-top:6mm;break-after:avoid}h4{font-size:11pt;break-after:avoid}p{orphans:3;widows:3}table{font-size:8pt;line-height:1.35}thead{display:table-header-group}tr{break-inside:avoid}th,td{padding:2mm}.table-wrap{overflow:visible;margin:4mm 0}code{font-size:8pt}.flow{break-inside:avoid;padding:2mm;margin:4mm 0}.flow img{max-height:205mm;width:100%;object-fit:contain}.flow figcaption{font-size:8pt}#przeplywy h3{break-before:page}.wireframes{display:block}.wireframes article{break-inside:avoid;margin:0 0 5mm;padding:3mm}.wireframes svg{max-height:64mm}.wireframes article h2{font-size:11pt}.wireframes article p{font-size:8pt}a{color:inherit;text-decoration:none}.contents-list a{padding:3mm 0}.metadata,.footnote{font-size:9pt}}
</style></head><body id="top">
<div class="layout"><aside class="sidebar" aria-label="Nawigacja dokumentacji"><span class="brand">BLACK<br>KNIGHTS</span><small>Dokumentacja projektowa<br>Wydanie końcowe · 1.0</small><nav><a href="#top">Strona tytułowa</a><a href="#specyfikacja">01 · Specyfikacja</a><a href="#przeplywy">02 · Przepływy i nawigacja</a><a href="#makiety">03 · Makiety ekranów</a><a href="#style-guide">04 · Przewodnik stylów</a></nav><p class="helper">Wydruk i zapis do PDF: Ctrl+P.<br>Grafiki można otworzyć osobno, aby obejrzeć je w pełnym rozmiarze.</p></aside>
<main class="content"><header class="cover"><span class="eyebrow">Gra karciana 1 na 1 · desktop · Windows</span><h1>Black Knights</h1><p class="subtitle">Dokumentacja projektowa</p><p class="lead">Specyfikacja funkcjonalna i projekt interfejsu gry karcianej inspirowanej blackjackiem. Dokument określa zakres realizacji, reguły rozgrywki, ścieżki użytkownika, strukturę ekranów, standard wizualny i kryteria odbioru.</p><div class="metadata"><span>Wersja <strong>1.0 — wydanie końcowe</strong></span><span>Data <strong>25.11.2026</strong></span><span>Dokumentacja <strong>PL</strong> · Interfejs <strong>EN</strong></span></div>
<div class="actions"><button class="primary" type="button" onclick="window.print()">Drukuj / zapisz PDF</button><a href="diagramy.html">Diagramy osobno</a><a href="wireframes.html">Makiety osobno</a></div>
<h3>Spis treści</h3><div class="contents-list"><a href="#specyfikacja">01 · Specyfikacja projektu <span>Cel, zakres, funkcje, reguły i odbiór</span></a><a href="#przeplywy">02 · Przepływy użytkownika i nawigacja <span>6 diagramów ze ścieżkami i decyzjami</span></a><a href="#makiety">03 · Makiety ekranów <span>Układ wszystkich 16 widoków</span></a><a href="#style-guide">04 · Przewodnik stylów <span>Kolory, typografia, ikony i komponenty</span></a></div></header>
<section id="specyfikacja" class="chapter">${spec}</section>
<section id="przeplywy" class="chapter">${flows}</section>
<section id="makiety" class="chapter"><h2>Makiety ekranów</h2><p>Makiety przedstawiają strukturę i hierarchię elementów wszystkich 16 widoków. Proporcja 16:9, siatka bazowa 640×360. Numeracja odpowiada katalogowi ekranów i diagramom nawigacji. Szarości oznaczają obszary układu; docelowe kolory i typografię określa przewodnik stylów.</p><p class="screen-only"><a href="wireframes.html">Otwórz makiety w większym podglądzie ↗</a></p><div class="wireframes">${wireframes}</div></section>
<section id="style-guide" class="chapter">${guide}</section>
<footer>Black Knights · Dokumentacja projektowa · Wersja 1.0 · 25.11.2026</footer></main></div></body></html>`;
fs.writeFileSync(path.join(root, 'index.html'), html);
console.log('index.html: specyfikacja, 6 diagramów, 16 makiet, przewodnik stylów.');
