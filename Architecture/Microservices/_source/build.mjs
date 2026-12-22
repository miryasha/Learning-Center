// Builds the course from _source into self-contained pages.
// (Self-contained: nothing outside this course folder is needed. The start page's extra facts come from course.json "hubSpec".)
//
//   node "_source/build.mjs"        (run from anywhere)
//
// Input
//   course.json           title, the parts, one entry per module (in order), and "hubSpec" ([label, value] pairs)
//   pages/<id>.html       the body of each module (sections only)
//   pages/hub.html        the start page's introduction
//   template/style.css    shared look, copied into every page
//   template/script.js    theme, navigation + search, progress, and the interactive parts
//
// Output (next to _source)
//   index.html                                        the start page: progress, parts, every decision
//   Part N - <part folder>/NN - <module folder>/index.html   one self-contained page per module
//
// Every page carries its own CSS, script and navigation, so a module folder can be zipped and shared on its own.
// Module numbers come from the order in course.json; when a module moves, its old folder is removed.
//
// Placeholders a page body may use
//   {{link:id}}  {{link:id|text}}  {{link:id#anchor|text}}   a link to another module (or a section of it)
//   {{href:id}}  {{href:id#anchor}}                           the URL only
//   {{count:modules}}                                         how many modules the course has
//   {{root:path}}  {{root:path|text}}                          a file or folder under the course folder, e.g.
//                                                             {{root:Examples/InventoryDesk/README.md|the README}}
//
// Checks (the build fails on any): unknown module ids, links to sections that do not exist, {{root:}} paths that do not
// exist, duplicate ids,
// a "<" inside a code block (write &lt;), a decision with other than two options, a quiz (the course has none, on purpose:
// nothing is scored; a reader learns by doing, and asks an AI assistant when stuck).

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const SRC = path.dirname(fileURLToPath(import.meta.url));
const OUT = path.resolve(SRC, '..');
const C = JSON.parse(fs.readFileSync(path.join(SRC, 'course.json'), 'utf8'));
const css = fs.readFileSync(path.join(SRC, 'template', 'style.css'), 'utf8');
const js = fs.readFileSync(path.join(SRC, 'template', 'script.js'), 'utf8');

const esc = (s) => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const plain = (s) => String(s).replace(/<[^>]+>/g, ' ').replace(/&gt;/g, '>').replace(/&lt;/g, '<').replace(/&amp;/g, '&').replace(/&[a-z]+;/g, ' ').replace(/\s+/g, ' ').trim();

const order = C.parts.flatMap((p) => p.modules);
const mods = C.modules;
const partOf = {};
C.parts.forEach((p) => p.modules.forEach((id) => { partOf[id] = p; }));
const numberOf = (id) => order.indexOf(id) + 1;
const nn = (id) => String(numberOf(id)).padStart(2, '0');
const partFolder = (p) => `Part ${p.n} - ${p.folder}`;
const modFolder = (id) => `${nn(id)} - ${mods[id].folder}`;
const relFromRoot = (id) => `${partFolder(partOf[id])}/${modFolder(id)}/index.html`;
const fromModule = (id) => encodeURI(`../../${relFromRoot(id)}`);
const fromRoot = (id) => encodeURI(relFromRoot(id));

const problems = [];
const warnings = [];
const anchorRefs = [];
for (const id of order) if (!mods[id]) problems.push(`course.json: part lists "${id}" but there is no module entry for it`);

// ---- read every page first: sections and tasks feed the navigation on every page ----
const bodies = {};
const outline = {};
function outlineOf(body) {
  // search keywords use the text a reader sees: link placeholders become their label, scripts and styles drop out
  body = body.replace(/<script[\s\S]*?<\/script>|<style[\s\S]*?<\/style>/g, '')
    .replace(/\{\{(?:link|href):[a-z0-9-]+(?:#[a-z0-9-]+)?(?:\|([^}]+))?\}\}/g, (m, t) => t || '')
    .replace(/\{\{root:[^|}]+(?:\|([^}]+))?\}\}/g, (m, t) => t || '');
  const secs = [];
  const re = /<section id="([a-z0-9-]+)"[^>]*>([\s\S]*?)<\/section>/g;
  let m;
  while ((m = re.exec(body))) {
    const h2 = /<h2>([\s\S]*?)<\/h2>/.exec(m[2]);
    const kw = [...m[2].matchAll(/<(?:b|h3|h4|span class="ui")[^>]*>([\s\S]*?)<\/(?:b|h3|h4|span)>/g)].map((x) => plain(x[1])).filter(Boolean);
    secs.push({ id: m[1], t: h2 ? plain(h2[1]) : m[1], kw: [...new Set(kw)].join(' ').slice(0, 600) });
  }
  const tasks = [];
  const starts = [...body.matchAll(/<(?:div|details) class="task" id="([a-z0-9-]+)"[^>]*>/g)];
  const sections = [...body.matchAll(/<section id="([a-z0-9-]+)"/g)];
  starts.forEach((s, k) => {
    const end = Math.min(...[starts[k + 1]?.index, body.indexOf('</section>', s.index)].filter((x) => x != null && x >= 0));
    const chunk = body.slice(s.index, end);
    const h3 = /<h3>([\s\S]*?)<\/h3>/.exec(chunk);
    let sec = null;
    for (const x of sections) if (x.index < s.index) sec = x[1];
    tasks.push({ id: s[1], t: h3 ? plain(h3[1]) : s[1], sec, kw: plain(chunk.replace(h3 ? h3[0] : '', '')).slice(0, 400) });
  });
  return { secs, tasks };
}
for (const id of order) {
  if (!mods[id]) continue;
  const file = path.join(SRC, 'pages', `${id}.html`);
  if (!fs.existsSync(file)) warnings.push(`pages/${id}.html: not written yet (a placeholder page was built)`);
  bodies[id] = fs.existsSync(file) ? fs.readFileSync(file, 'utf8') : '<section id="todo"><div class="tnum">Coming soon</div><h2>This module is not written yet</h2><p>Come back later.</p></section>';
  outline[id] = outlineOf(bodies[id]);
}

// ---- checks on each body ----
function check(where, html) {
  const noComments = html.replace(/<!--[\s\S]*?-->/g, '');
  const ids = [...noComments.matchAll(/\sid="([^"]+)"/g)].map((m) => m[1]);
  const seen = new Set();
  for (const i of ids) { if (seen.has(i)) problems.push(`${where}: id "${i}" is used twice`); seen.add(i); }
  for (const m of noComments.matchAll(/<pre class="code[^"]*"[^>]*>([\s\S]*?)<\/pre>/g)) {
    if (m[1].includes('<')) problems.push(`${where}: a code block holds "<" (write &lt; inside <pre class="code">): ${m[1].slice(Math.max(0, m[1].indexOf('<') - 30), m[1].indexOf('<') + 30).replace(/\s+/g, ' ')}`);
  }
  for (const m of html.matchAll(/<div class="choice2"[^>]*>([\s\S]*?)<!--\/choice2-->/g)) {
    const n = (m[1].match(/class="opt2/g) || []).length;
    if (n !== 2) problems.push(`${where}: a decision has ${n} options; every decision has exactly two`);
  }
  const c2 = (noComments.match(/<div class="choice2"/g) || []).length;
  const c2end = (html.match(/<!--\/choice2-->/g) || []).length;
  if (c2 !== c2end) problems.push(`${where}: every <div class="choice2"> must end with </div><!--/choice2--> (found ${c2} opening, ${c2end} closing)`);
  if (/class="quiz"|<section id="check"/.test(noComments)) {
    problems.push(`${where}: has a quiz. The course has no quizzes or scores, on purpose: teach with a how-to card, a game, a simulator or an exercise instead`);
  }
  for (const m of noComments.matchAll(/<div class="decide"([^>]*)>/g)) {
    if (!/data-a="/.test(m[1]) || !/data-b="/.test(m[1])) problems.push(`${where}: a decision helper needs data-a and data-b`);
  }
}
for (const id of order) if (bodies[id]) check(`pages/${id}.html`, bodies[id]);

// ---- links ----
function linkify(where, html, fromHub) {
  return html.split(/(<!--[\s\S]*?-->)/).map((part) => (part.startsWith('<!--') ? part : part
    .replace(/\{\{count:modules\}\}/g, String(order.length))
    .replace(/\{\{root:([^|}]+)(?:\|([^}]+))?\}\}/g, (m, rel, text) => {
      if (!fs.existsSync(path.join(OUT, rel))) { problems.push(`${where}: {{root:${rel}}} does not exist`); return m; }
      const url = encodeURI((fromHub ? '' : '../../') + rel);
      return text ? `<a href="${url}">${esc(text)}</a>` : url;
    })
    .replace(/\{\{href:([a-z0-9-]+)(#[a-z0-9-]+)?\}\}/g, (m, id, anchor) => {
      if (!mods[id]) { problems.push(`${where}: {{href:${id}}} is not a module`); return m; }
      if (anchor) anchorRefs.push({ where, id, anchor: anchor.slice(1) });
      return (fromHub ? fromRoot(id) : fromModule(id)) + (anchor || '');
    })
    .replace(/\{\{link:([a-z0-9-]+)(#[a-z0-9-]+)?(?:\|([^}]+))?\}\}/g, (m, id, anchor, text) => {
      if (!mods[id]) { problems.push(`${where}: {{link:${id}}} is not a module`); return m; }
      if (anchor) anchorRefs.push({ where, id, anchor: anchor.slice(1) });
      const label = text || `${mods[id].title} (module ${nn(id)})`;
      return `<a href="${(fromHub ? fromRoot(id) : fromModule(id)) + (anchor || '')}">${esc(label)}</a>`;
    }))).join('');
}

function navJson(current, fromHub) {
  const href = (id) => (fromHub ? fromRoot(id) : fromModule(id));
  return JSON.stringify({
    title: C.short || C.title, org: C.org, current, hub: fromHub ? 'index.html' : '../../index.html',
    parts: C.parts.map((p) => ({ n: p.n, title: p.title, mods: p.modules.filter((id) => mods[id]).map((id) => ({
      id, n: nn(id), title: mods[id].title, href: href(id), kw: (mods[id].tags || []).join(' ') + ' ' + plain(mods[id].card || ''),
      secs: outline[id].secs.map((s) => ({ id: s.id, t: s.t, kw: s.kw })), tasks: outline[id].tasks.map((t) => ({ id: t.id, t: t.t, sec: t.sec, kw: t.kw })),
    })) })),
  }).replace(/<\//g, '<\\/');
}

function shell({ title, nav, body }) {
  return `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${esc(title)}</title>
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
<nav class="sidenav" id="sidenav" aria-label="Course navigation"></nav>
${body}
</div>
<script type="application/json" id="navdata">${nav}</script>
<script>
${js}
</script>
</body>
</html>
`;
}

const footer = (fromHub) => `<footer class="foot">
  <span class="own">${esc(C.title)} &middot; &copy; ${esc(C.year)}${C.author ? ' ' + esc(C.author) : ''}${C.license ? ' &middot; ' + esc(C.license) + ': share and adapt it with credit, not for money' : ''}</span>
  <span>Progress and ticks are saved in this browser only.${fromHub ? ' <button type="button" class="resetp" id="resetProgress">Clear my progress</button>' : ''}</span>
</footer>`;

// ---- module pages ----
const decisions = [];
const written = new Set();
for (const id of order) {
  const m = mods[id];
  if (!m) continue;
  const p = partOf[id];
  const i = order.indexOf(id);
  const prev = order[i - 1], next = order[i + 1];
  let body = linkify(`pages/${id}.html`, bodies[id], false);
  const secIds = new Set(outline[id].secs.map((s) => s.id));

  for (const d of bodies[id].matchAll(/<div class="choice2" id="([a-z0-9-]+)"[^>]*>\s*<p class="cq">([\s\S]*?)<\/p>/g)) {
    decisions.push({ id, anchor: d[1], q: plain(d[2]) });
  }

  const modes = [];
  if (secIds.has('picture')) modes.push(['picture', '1', 'See it']);
  if (secIds.has('rules')) modes.push(['rules', '1', 'The rules']);
  const tryId = ['play', 'how-to'].find((s) => secIds.has(s));
  if (tryId) modes.push([tryId, '2', 'Try it']);
  if (secIds.has('decide')) modes.push(['decide', '2', 'Decide']);
  if (secIds.has('practice')) modes.push(['practice', '2', 'Practice']);

  const spec = [['Time', `${m.minutes} min`], ['Level', m.level], ['Part', `${p.n} · ${p.title}`], ...(m.spec || [])];
  const pageBody = `<main class="page">
  <a class="back" href="../../index.html">&larr; All modules</a>
  <header class="hd">
    <div class="eyebrow">Part ${p.n} &middot; ${esc(p.title)} &middot; Module ${nn(id)} of ${order.length}</div>
    <h1>${esc(m.title)}</h1>
    <p class="standfirst">${m.standfirst}</p>
    <div class="tags"><span class="tag lv">${esc(m.level)}</span>${(m.tags || []).map((t) => `<span class="tag">${esc(t)}</span>`).join('')}</div>
  </header>
  <dl class="spec">${spec.map(([k, v]) => `<div><dt>${esc(k)}</dt><dd>${v}</dd></div>`).join('')}</dl>
  ${m.learn && m.learn.length ? `<div class="learn"><span class="h">By the end of this module you can</span><ul>${m.learn.map((x) => `<li>${x}</li>`).join('')}</ul></div>` : ''}
  ${modes.length ? `<nav class="modes" aria-label="On this page">${modes.map(([a, k, t]) => `<a href="#${a}"><i>${k}</i>${t}</a>`).join('')}</nav>` : ''}
${body}
  <div class="donebox" data-id="${id}"><button type="button" class="btn primary">Mark this module done</button><span class="dt"></span></div>
  <nav class="pn">${prev ? `<a href="${fromModule(prev)}"><span>&larr; Previous &middot; ${nn(prev)}</span>${esc(mods[prev].title)}</a>` : '<a href="../../index.html"><span>&larr; Back</span>All modules</a>'}${next ? `<a class="nx" href="${fromModule(next)}"><span>Next &middot; ${nn(next)} &rarr;</span>${esc(mods[next].title)}</a>` : '<a class="nx" href="../../index.html"><span>Finished &rarr;</span>All modules</a>'}</nav>
  ${footer(false)}
</main>`;
  const html = shell({ title: `${nn(id)} · ${m.title} · ${C.short || C.title}`, nav: navJson(id, false), body: pageBody });
  const dir = path.join(OUT, partFolder(p), modFolder(id));
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(path.join(dir, 'index.html'), html);
  written.add(path.join(partFolder(p), modFolder(id)));
}

// ---- anchors that links point at must exist ----
for (const r of anchorRefs) {
  const b = bodies[r.id] || '';
  if (!new RegExp(`\\sid="${r.anchor}"`).test(b)) problems.push(`${r.where}: links to ${r.id}#${r.anchor}, which does not exist`);
}

// ---- the start page ----
{
  const hubSrc = fs.existsSync(path.join(SRC, 'pages', 'hub.html')) ? fs.readFileSync(path.join(SRC, 'pages', 'hub.html'), 'utf8') : '';
  check('pages/hub.html', hubSrc);
  const intro = linkify('pages/hub.html', hubSrc, true);
  const partsHtml = C.parts.map((p) => `
  <div class="part"><span class="part-n">PART ${p.n}</span><span class="part-t">${esc(p.title)}</span><span class="part-d">${esc(p.desc)}</span>
    <div class="partbar" data-partbar="${p.modules.join(' ')}"><div class="prog"><i></i></div><span class="pt"></span></div></div>
  <div class="cards">${p.modules.filter((id) => mods[id]).map((id) => `
    <a class="card" data-id="${id}" href="${fromRoot(id)}"><span class="no">MODULE ${nn(id)}</span><span class="ct">${esc(mods[id].title)}</span><span class="cd">${mods[id].card}</span><span class="meta">${mods[id].minutes} min &middot; ${esc(mods[id].level)}</span></a>`).join('')}
  </div>`).join('\n');
  const decHtml = decisions.length ? `
  <section id="decisions">
    <div class="tnum">Every decision in the course</div>
    <h2>${decisions.length} decisions, each between two options</h2>
    <p>Each decision in the course has exactly two options and a default to start from. Here they all are, so you can find one again quickly.</p>
    <div class="decidx">${decisions.map((d) => `<a href="${fromRoot(d.id)}#${d.anchor}"><span>${esc(d.q)}</span><small>Module ${nn(d.id)} &middot; ${esc(mods[d.id].title)}</small></a>`).join('')}</div>
  </section>` : '';
  const total = order.reduce((s, id) => s + (mods[id] ? mods[id].minutes : 0), 0);
  const page = `<main class="page">
  <header class="hd">
    <div class="eyebrow">${esc(C.org)}</div>
    <h1>${esc(C.title)}</h1>
    <p class="standfirst">${C.standfirst}</p>
    <div class="tags">${(C.tags || []).map((t) => `<span class="tag">${esc(t)}</span>`).join('')}</div>
  </header>
  <dl class="spec"><div><dt>Modules</dt><dd>${order.length} in ${C.parts.length} parts</dd></div><div><dt>Time</dt><dd>about ${Math.round(total / 60)} hours, plus practice</dd></div>${(C.hubSpec || []).map(([k, v]) => `<div><dt>${esc(k)}</dt><dd>${v}</dd></div>`).join('')}</dl>
  <div class="nextup" id="nextup"></div>
  <div class="partbar" id="totalbar" style="max-width:48rem"><div class="prog"><i></i></div><span class="pt"></span></div>
${intro}
  <section id="modules">
    <div class="tnum">The course</div>
    <h2>Finish the parts in order: each one builds on the last</h2>
    ${partsHtml}
  </section>
${decHtml}
  ${footer(true)}
</main>`;
  fs.writeFileSync(path.join(OUT, 'index.html'), shell({ title: C.title, nav: navJson('hub', true), body: page }));
}

// ---- remove module folders that no longer belong (only if they hold nothing but index.html) ----
for (const d of fs.readdirSync(OUT, { withFileTypes: true })) {
  if (!d.isDirectory() || !/^Part \d+ - /.test(d.name)) continue;
  const pdir = path.join(OUT, d.name);
  for (const s of fs.readdirSync(pdir, { withFileTypes: true })) {
    if (!s.isDirectory()) continue;
    const rel = path.join(d.name, s.name);
    if (written.has(rel)) continue;
    const files = fs.readdirSync(path.join(pdir, s.name));
    if (files.every((f) => f === 'index.html')) { fs.rmSync(path.join(pdir, s.name), { recursive: true }); console.log(`removed old folder: ${rel}`); }
  }
  if (!fs.readdirSync(pdir).length) { fs.rmdirSync(pdir); console.log(`removed empty folder: ${d.name}`); }
}

for (const w of warnings) console.log('note: ' + w);
if (problems.length) {
  console.error(`\n${problems.length} problem(s):`);
  for (const p of problems) console.error('  - ' + p);
  process.exitCode = 1;
} else {
  const n = order.filter((id) => fs.existsSync(path.join(SRC, 'pages', `${id}.html`))).length;
  console.log(`Built ${order.length} modules (${n} written), ${decisions.length} decisions, start page index.html. No problems.`);
}
