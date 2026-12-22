// Builds the document from _source into one self-contained page: ../index.html
//
//   node "_source/build.mjs"        (run from anywhere)
//
// Input
//   doc.json             title, the facts under the title, what the reader gets
//   page.html            the body: sections only
//   template/style.css   the look (the same as the Architecture courses), copied into the page
//   template/script.js   theme, the left menu + search, and the interactive parts (steppers, tabs, decisions, file tree)
//
// Checks (the build fails on any): an id used twice, a "<" inside a code block (write &lt;), a decision with other than
// two options, a decision helper without data-a and data-b, a quiz (none, on purpose).

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const SRC = path.dirname(fileURLToPath(import.meta.url));
const OUT = path.resolve(SRC, '..');
const D = JSON.parse(fs.readFileSync(path.join(SRC, 'doc.json'), 'utf8'));
const css = fs.readFileSync(path.join(SRC, 'template', 'style.css'), 'utf8');
const js = fs.readFileSync(path.join(SRC, 'template', 'script.js'), 'utf8');
const body = fs.readFileSync(path.join(SRC, 'page.html'), 'utf8');

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const plain = (s) => String(s).replace(/<[^>]+>/g, ' ').replace(/&gt;/g, '>').replace(/&lt;/g, '<').replace(/&amp;/g, '&').replace(/&[a-z]+;/g, ' ').replace(/\s+/g, ' ').trim();

// ---- checks ----
const problems = [];
const noComments = body.replace(/<!--[\s\S]*?-->/g, '');
const seen = new Set();
for (const m of noComments.matchAll(/\sid="([^"]+)"/g)) { if (seen.has(m[1])) problems.push(`id "${m[1]}" is used twice`); seen.add(m[1]); }
for (const m of noComments.matchAll(/<pre class="code[^"]*"[^>]*>([\s\S]*?)<\/pre>/g)) {
  if (m[1].includes('<')) problems.push(`a code block holds "<" (write &lt;): ${m[1].slice(Math.max(0, m[1].indexOf('<') - 30), m[1].indexOf('<') + 30).replace(/\s+/g, ' ')}`);
}
for (const m of body.matchAll(/<div class="choice2"[^>]*>([\s\S]*?)<!--\/choice2-->/g)) {
  const n = (m[1].match(/class="opt2/g) || []).length;
  if (n !== 2) problems.push(`a decision has ${n} options; every decision has exactly two`);
}
if ((noComments.match(/<div class="choice2"/g) || []).length !== (body.match(/<!--\/choice2-->/g) || []).length) {
  problems.push('every <div class="choice2"> must end with </div><!--/choice2-->');
}
for (const m of noComments.matchAll(/<div class="decide"([^>]*)>/g)) {
  if (!/data-a="/.test(m[1]) || !/data-b="/.test(m[1])) problems.push('a decision helper needs data-a and data-b');
}
if (/class="quiz"|<section id="check"/.test(noComments)) problems.push('has a quiz: this material has none, on purpose');
for (const m of noComments.matchAll(/href="#([a-z0-9-]+)"/g)) if (!seen.has(m[1])) problems.push(`links to #${m[1]}, which does not exist`);

// ---- the left menu: this page's sections ----
const secs = [];
for (const m of noComments.matchAll(/<section id="([a-z0-9-]+)"[^>]*>([\s\S]*?)<\/section>/g)) {
  const h2 = /<h2>([\s\S]*?)<\/h2>/.exec(m[2]);
  const kw = [...m[2].matchAll(/<(?:b|h3|h4)[^>]*>([\s\S]*?)<\/(?:b|h3|h4)>/g)].map((x) => plain(x[1])).filter(Boolean);
  secs.push({ id: m[1], t: h2 ? plain(h2[1]) : m[1], kw: [...new Set(kw)].join(' ').slice(0, 600) });
}
const nav = JSON.stringify({
  title: D.short, org: D.org, current: 'doc', hub: 'index.html',
  parts: [{ n: '', title: D.short, mods: [{ id: 'doc', n: '', title: D.title, href: 'index.html', kw: (D.tags || []).join(' '), secs, tasks: [] }] }],
}).replace(/<\//g, '<\\/');

const has = (id) => secs.some((s) => s.id === id);
const modes = [['picture', '1', 'See it'], ['rules', '1', 'The rules'], ['two-kinds', '2', 'Compare'], ['decide', '2', 'Decide']].filter(([id]) => has(id));

const page = `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${esc(D.title)} · ${esc(D.short)}</title>
<style>
${css}
</style>
</head>
<body>
<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs>
  <marker id="ah" markerWidth="9" markerHeight="9" refX="7" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 z" style="fill:var(--ink-3)"/></marker>
  <marker id="aha" markerWidth="9" markerHeight="9" refX="7" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 z" style="fill:var(--accent)"/></marker>
  <marker id="ahg" markerWidth="9" markerHeight="9" refX="7" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 z" style="fill:var(--good)"/></marker>
  <marker id="ahb" markerWidth="9" markerHeight="9" refX="7" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 z" style="fill:var(--bad)"/></marker>
</defs></svg>
<div class="topbar"><button class="navbtn" id="navBtn" type="button">Menu</button><button class="themebtn" id="themeBtn" type="button">Light / dark</button></div>
<div class="scrim" id="scrim"></div>
<div class="layout">
<nav class="sidenav" id="sidenav" aria-label="Page navigation"></nav>
<main class="page">
  <header class="hd">
    <div class="eyebrow">${esc(D.org)}</div>
    <h1>${esc(D.title)}</h1>
    <p class="standfirst">${D.standfirst}</p>
    <div class="tags">${(D.tags || []).map((t) => `<span class="tag">${esc(t)}</span>`).join('')}</div>
  </header>
  <dl class="spec">${(D.spec || []).map(([k, v]) => `<div><dt>${esc(k)}</dt><dd>${v}</dd></div>`).join('')}</dl>
  ${D.learn && D.learn.length ? `<div class="learn"><span class="h">By the end of this page you can</span><ul>${D.learn.map((x) => `<li>${x}</li>`).join('')}</ul></div>` : ''}
  ${modes.length ? `<nav class="modes" aria-label="On this page">${modes.map(([a, k, t]) => `<a href="#${a}"><i>${k}</i>${t}</a>`).join('')}</nav>` : ''}
${body}
  <footer class="foot">
    <span class="own">${esc(D.title)} &middot; &copy; ${esc(D.year)}${D.author ? ' ' + esc(D.author) : ''}${D.license ? ' &middot; ' + esc(D.license) + ': share and adapt it with credit, not for money' : ''}</span>
    <span>Ticks are saved in this browser only.</span>
  </footer>
</main>
</div>
<script type="application/json" id="navdata">${nav}</script>
<script>
${js}
</script>
</body>
</html>
`;

if (problems.length) {
  console.error(`${problems.length} problem(s):`);
  for (const p of problems) console.error('  - ' + p);
  process.exitCode = 1;
} else {
  fs.writeFileSync(path.join(OUT, 'index.html'), page);
  const diagrams = (body.match(/<svg class="diagram/g) || []).length;
  const decisions = (body.match(/<div class="choice2"/g) || []).length;
  console.log(`Built index.html: ${secs.length} sections, ${diagrams} diagrams, ${decisions} decisions. No problems.`);
}
