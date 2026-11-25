const fs = require('node:fs');
const path = require('node:path');
const { renderGraph } = require('./layout.cjs');

const root = path.resolve(__dirname, '..');
const source = fs.readFileSync(path.join(root, '02-przeplywy-i-nawigacja.md'), 'utf8');
const names = ['01-szybka-gra', '02-konto-i-online', '03-prywatny-pojedynek', '04-kampania', '05-akcje-i-polaczenie', '06-nawigacja'];
const sections = [...source.matchAll(/## (\d+)\. ([^\n]+)\r?\n[\s\S]*?```mermaid\r?\n([\s\S]*?)```/g)];
const escape = s => s.replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
function parse(body) {
  const nodes = new Map(), edges = [];
  function node(s) {
    const m = s.trim().match(/^([A-Z][A-Z0-9]*)(?:\(\[([^\]]*)\]\)|\[([^\]]*)\]|\{([^}]*)\})?$/);
    if (!m) throw Error('Nieprawidłowy węzeł: ' + s);
    const id = m[1];
    if (!nodes.has(id) || m[2] || m[3] || m[4]) nodes.set(id, { id, label: m[2] || m[3] || m[4] || id, kind: m[2] ? 'terminal' : m[4] ? 'decision' : 'action' });
    return id;
  }
  for (const line of body.trim().split(/\r?\n/).slice(1)) {
    if (!line.trim()) continue;
    const m = line.match(/^\s*(.*?)\s+-->\s*(?:\|([^|]*)\|\s*)?(.*?)\s*$/);
    if (!m) throw Error('Nieprawidłowe połączenie: ' + line);
    edges.push({ from: node(m[1]), label: m[2] || '', to: node(m[3]) });
  }
  return { nodes, edges, direction: body.trim().startsWith('flowchart LR') ? 'LR' : 'TB' };
}
(async () => {
  if (sections.length !== 6) throw Error('Oczekiwano sześciu diagramów źródłowych.');
  const out = path.join(root, 'diagramy'); fs.mkdirSync(out, { recursive: true });
  const cards = [], links = [];
  for (let index = 0; index < sections.length; index++) {
    const [, number, title, body] = sections[index]; const { nodes, edges, direction } = parse(body);
    let svg = renderGraph(nodes, edges, direction);
    svg = svg.replace(/<svg\b/, '<svg role="img" aria-labelledby="title-' + number + ' desc-' + number + '"').replace(/(<svg[^>]*>)/, '$1\n<title id="title-' + number + '">' + escape(title) + '</title>\n<desc id="desc-' + number + '">Diagram: ' + nodes.size + ' węzłów i ' + edges.length + ' opisanych połączeń. Pełny opis w dokumencie przepływów i nawigacji.</desc>');
    const filename = names[index] + '.svg'; fs.writeFileSync(path.join(out, filename), svg);
    const note = index === 5 ? 'Mapa wszystkich 16 widoków. Powroty pominięte na mapie opisano w tabeli w dokumencie źródłowym.' : 'Pełny przepływ z decyzjami, błędami i ścieżkami powrotu. Numery S01–S16 odpowiadają makietom.';
    cards.push(`<section id="d${number}"><header><div><span class="eyebrow">DIAGRAM ${number.padStart(2, '0')}</span><h2>${escape(title)}</h2><p>${note}</p></div><a class="download" href="diagramy/${filename}" download>Pobierz SVG ↓</a></header><div class="diagram">${svg}</div><p class="meta">${nodes.size} węzłów · ${edges.length} połączeń · <a href="diagramy/${filename}" target="_blank" rel="noopener">Otwórz pełny rozmiar ↗</a></p></section>`);
    links.push(`<a href="#d${number}">${number.padStart(2, '0')} ${escape(title)}</a>`);
    console.log(filename + ': ' + nodes.size + ' nodes, ' + edges.length + ' edges');
  }
  const html = `<!doctype html>
<html lang="pl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Black Knights — diagramy</title>
<style>*{box-sizing:border-box}html{scroll-behavior:smooth}body{margin:0;background:#eef2f6;color:#172b4d;font:16px/1.55 "Segoe UI",system-ui,sans-serif}main{max-width:1500px;margin:auto;padding:40px 32px}h1{font-size:36px;line-height:1.15;margin:8px 0 18px}h2{font-size:23px;line-height:1.25;margin:5px 0 8px}p{margin:8px 0;color:#526379}.intro{max-width:1050px}.eyebrow{font-size:12px;letter-spacing:.15em;font-weight:700;color:#617895}a{color:#275e9d;text-underline-offset:3px}nav{display:flex;flex-wrap:wrap;gap:8px;margin:26px 0}nav a,.download{border:1px solid #c9d5e3;border-radius:7px;padding:8px 12px;background:white;text-decoration:none;font-size:14px}.legend{display:flex;flex-wrap:wrap;gap:16px;margin:24px 0 32px;font-size:14px}.legend span{display:flex;gap:8px;align-items:center}.key{display:inline-block;width:22px;height:16px;border:1px solid #94a3b8;border-radius:3px;background:#f1f5f9}.terminal{background:#172b4d;border-radius:12px}.screen{background:#e5efff;border-color:#6c94c4}.decision{background:#fff3cf;border-color:#b68b29;transform:rotate(45deg);width:14px;height:14px;margin-right:4px}section{background:white;border:1px solid #d5deea;border-radius:12px;margin:0 0 32px;padding:24px;scroll-margin-top:16px}section header{display:flex;justify-content:space-between;align-items:start;gap:24px;border-bottom:1px solid #e2e8f0;padding-bottom:18px}.download{white-space:nowrap}.diagram{padding:24px 0;overflow-x:auto}.diagram svg{display:block;width:100%;height:auto;min-width:760px;max-height:none}.meta{border-top:1px solid #e2e8f0;padding-top:12px;font-size:13px}footer{font-size:14px;padding-bottom:24px}@media(max-width:800px){main{padding:24px 14px}h1{font-size:28px}section{padding:16px}section header{display:block}.download{display:inline-block;margin-top:12px}.diagram{max-height:85vh;overflow:auto}}@media print{@page{size:A3 portrait;margin:12mm}body{background:white}main{max-width:none;padding:0}nav,.download,footer{display:none}section{border:0;border-radius:0;break-before:page;break-inside:avoid;margin:0;padding:0}section header{padding-bottom:8px}.diagram{overflow:visible;padding:10px 0}.diagram svg{min-width:0;width:100%;max-height:326mm}.meta{font-size:10px}.intro p{font-size:13px}.legend{font-size:12px}}</style></head>
<body><main><div class="intro"><span class="eyebrow">BLACK KNIGHTS / SPECYFIKACJA UX</span><h1>Przepływy użytkownika<br>i mapa nawigacji</h1><p>Sześć diagramów przedstawiających ścieżki gry, decyzje i obsługę wyjątków. Grafiki wektorowe zachowują ostrość przy powiększaniu. Strona działa bez internetu i dodatkowych narzędzi.</p><p>Wersja 1.0 · 25.11.2026 · <a href="index.html#przeplywy">Opis przepływów</a> · <a href="wireframes.html">Makiety ekranów</a> · <a href="index.html">Dokumentacja projektowa</a></p></div>
<nav aria-label="Diagramy">${links.join('')}</nav><div class="legend" aria-label="Legenda"><span><i class="key terminal"></i>Początek / koniec</span><span><i class="key screen"></i>Widok aplikacji</span><span><i class="key"></i>Czynność</span><span><i class="key decision"></i>Decyzja / zdarzenie</span><span>→ Kierunek przejścia; opis przy strzałce określa warunek</span></div>
<p>Na mniejszym ekranie diagram można przewijać w bok. „Otwórz pełny rozmiar” pozwala powiększyć pojedynczy SVG. Wydruk / zapis do PDF: Ctrl+P, zalecany format A3; każdy diagram zaczyna się na nowej stronie.</p>${cards.join('\n')}<footer>Wszystkie przejścia pochodzą z dokumentu 02. Opisy zachowania, powrotów i ograniczeń pozostają częścią specyfikacji.</footer></main></body></html>`;
  fs.writeFileSync(path.join(root, 'diagramy.html'), html);
})();
