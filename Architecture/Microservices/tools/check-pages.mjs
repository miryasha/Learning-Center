// Opens every built course page in a headless browser (Edge or Chrome), plays every interactive part, and reports
// anything broken. Uses a throwaway browser profile, so the reader's real progress is never touched.
// (Apps/Desktop/skills/tools/check-course-pages.mjs, plus the diagram checks this picture-first course needs.)
//
//   node tools/check-pages.mjs [course folder] [--json out.json] [--shots folder] [--only text]
//
//   --shots folder   also save a PNG of every diagram (all steps shown), to look at them
//   --only text      check only the pages whose path contains this text
//
// A page FAILS when: a script error or console error happens; a quiz is on it (the course has none, on purpose);
// a decision does not have exactly two options; a sorting game has an item with no matching bin; a link placeholder
// ({{...}}) was left unbuilt; an image does not load; a module page has no "Mark this module done" button;
// a diagram's text does not fit inside the box it sits in, spills outside the drawing, crosses a box it is not in,
// or covers another text that is shown at the same step.
// Exit code: 0 when every page passes, 1 otherwise, 2 when no browser could be started.
// Needs Node 22 or newer (built-in fetch and WebSocket).

import { spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const args = process.argv.slice(2);
const valueOf = (flag) => { const i = args.indexOf(flag); return i >= 0 ? args[i + 1] : null; };
const jsonOut = valueOf('--json');
const shotsDir = valueOf('--shots') ? path.resolve(valueOf('--shots')) : null;
const only = valueOf('--only');
const positional = args.filter((a, i) => !a.startsWith('--') && !['--json', '--shots', '--only'].includes(args[i - 1]));
const ROOT = path.resolve(positional[0] || path.join(here, '..'));
if (shotsDir) fs.mkdirSync(shotsDir, { recursive: true });

const BROWSERS = [
  process.env.BROWSER,
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  path.join(process.env.LOCALAPPDATA || '', 'Google/Chrome/Application/chrome.exe'),
].filter(Boolean);
const browser = BROWSERS.find((b) => fs.existsSync(b));
if (!browser) { console.error('No Edge or Chrome found. Set BROWSER to the path of msedge.exe or chrome.exe.'); process.exit(2); }

const pages = [path.join(ROOT, 'index.html')];
for (const p of fs.readdirSync(ROOT).filter((d) => /^Part \d+ - /.test(d)).sort())
  for (const m of fs.readdirSync(path.join(ROOT, p)).sort()) {
    const f = path.join(ROOT, p, m, 'index.html');
    if (fs.existsSync(f)) pages.push(f);
  }
if (only) pages.splice(0, pages.length, ...pages.filter((f) => f.replace(/\\/g, '/').includes(only)));

const PORT = 9300 + Math.floor(Math.random() * 90);
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'course-check-'));
const proc = spawn(browser, ['--headless=new', '--disable-gpu', '--no-first-run', `--remote-debugging-port=${PORT}`,
  '--disable-renderer-backgrounding', '--disable-background-timer-throttling', '--disable-backgrounding-occluded-windows',
  `--user-data-dir=${profile}`, 'about:blank'], { stdio: 'ignore' });
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

let ready = false;
for (let i = 0; i < 60 && !ready; i++) { try { await (await fetch(`http://127.0.0.1:${PORT}/json/version`)).json(); ready = true; } catch { await sleep(250); } }
if (!ready) { console.error(`The browser did not start: ${browser}`); proc.kill(); process.exit(2); }

const target = (await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json()).find((t) => t.type === 'page');
const ws = new WebSocket(target.webSocketDebuggerUrl);
await new Promise((r) => ws.addEventListener('open', r));
let seq = 0;
const waiting = new Map();
const errors = [];
ws.addEventListener('message', (e) => {
  const m = JSON.parse(e.data);
  if (m.id && waiting.has(m.id)) { waiting.get(m.id)(m); waiting.delete(m.id); }
  if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.exception?.description || m.params.exceptionDetails.text);
  if (m.method === 'Runtime.consoleAPICalled' && m.params.type === 'error') errors.push('console.error: ' + m.params.args.map((a) => a.value || a.description).join(' '));
  if (m.method === 'Log.entryAdded' && m.params.entry.level === 'error') errors.push(m.params.entry.text + (m.params.entry.url ? ` (${m.params.entry.url})` : ''));
});
// Every request gets an answer within 60 seconds: a browser that never answers gives { timedOut: true } instead of a hang.
const send = (method, params = {}, ms = 60000) => new Promise((r) => {
  const i = ++seq;
  const timer = setTimeout(() => { waiting.delete(i); r({ timedOut: true }); }, ms);
  waiting.set(i, (m) => { clearTimeout(timer); r(m); });
  ws.send(JSON.stringify({ id: i, method, params }));
});
await send('Runtime.enable'); await send('Page.enable'); await send('Log.enable');

// Runs inside each page: use every interactive part the way a reader would, and count what is wrong.
const PROBE = `(async () => {
  const q = (s) => [...document.querySelectorAll(s)];
  const r = { problems: [] };
  r.sections = q('section[id]').length;
  if (q('.quiz').length) r.problems.push('a quiz is on the page: the course has no quizzes or scores, on purpose');
  q('.choice2').forEach(c => { const n = c.querySelectorAll('.opt2').length; if (n !== 2) r.problems.push('decision ' + c.id + ' has ' + n + ' options'); });
  r.decisions = q('.choice2').length;
  q('.decide').forEach(d => d.querySelectorAll('.dq').forEach(dq => dq.querySelector('.yn button')?.click()));
  q('.decide').forEach(d => { if (!d.querySelector('.dres .pick')) r.problems.push('a decision helper gave no answer'); });
  for (const s of q('.sorter')) {
    const n = s.querySelectorAll('ol.items>li').length;
    for (let i = 0; i < n; i++) {
      const want = s.querySelectorAll('ol.items>li')[i].getAttribute('data-bin');
      const b = s.querySelector('.bins button[data-bin="' + want + '"]');
      if (!b) { r.problems.push('sorter ' + s.id + ': no bin "' + want + '"'); break; }
      b.click(); s.querySelector('[data-n]')?.click();
    }
    if (s.querySelector('.wrong')) r.problems.push('sorter ' + s.id + ' marked a right answer wrong');
  }
  q('.tree .nm').slice(0, 5).forEach(n => n.click());
  q('.stepper .ctl [data-a=next]').forEach(b => { for (let i = 0; i < 12; i++) b.click(); });
  for (const b of q('.sim button')) { try { if (!b.disabled) b.click(); } catch (e) { r.problems.push('simulator button threw: ' + e); } }
  r.taskCards = q('details.task').length;
  const isModule = !!document.querySelector('a.back');
  const done = document.querySelector('.donebox button');
  if (isModule && !done) r.problems.push('no "Mark this module done" button');
  if (done) { done.click(); done.click(); }
  if (document.body.innerHTML.match(/\\{\\{(link|href|root|count):/)) r.problems.push('an unbuilt {{...}} placeholder is on the page');
  await new Promise(res => setTimeout(res, 2500));
  for (const i of q('img')) {   // lazy images load only when scrolled to: ask for each one, then wait for it
    i.loading = 'eager';
    try { await i.decode(); } catch (e) { r.problems.push('image does not load: ' + i.getAttribute('src')); }
  }
  return r;
})()`;

// Runs inside each page before PROBE: opens everything folded, shows every tab and every step, then measures each
// diagram's text against the boxes around it. A text "sits in" the smallest box (not a dashed zone) that holds its
// middle; it must fit inside that box, with 4px to spare left and right. A text that sits in no box must not cross one.
// Two texts may overlap only if they are never shown at the same step (their data-on lists share no step).
const DIAGRAMS = `(() => {
  const q = (s, el = document) => [...el.querySelectorAll(s)];
  document.querySelector('.topbar')?.style.setProperty('display', 'none');
  q('details').forEach(d => { d.open = true; });
  q('.tabs .tab').forEach(t => t.classList.add('on'));
  q('.stepper .ctl [data-a=all]').forEach(b => b.click());
  const problems = [], shots = [];
  const stepsOf = (el) => { const h = el.closest('[data-on]'); return h ? h.getAttribute('data-on').split(/[\\s,]+/).filter(Boolean) : null; };
  const together = (a, b) => !a || !b || a.some(x => b.includes(x));
  const label = (t) => '"' + t.textContent.trim().slice(0, 40) + '"';
  const cross = (a, b) => [Math.min(a.right, b.right) - Math.max(a.left, b.left), Math.min(a.bottom, b.bottom) - Math.max(a.top, b.top)];
  q('svg.diagram').forEach((svg, n) => {
    const sb = svg.getBoundingClientRect();
    if (!sb.width) return;
    const sec = svg.closest('section[id]');
    const where = 'diagram ' + (n + 1) + (sec ? ' in #' + sec.id : '');
    shots.push({ n: n + 1, x: sb.left + scrollX, y: sb.top + scrollY, w: sb.width, h: sb.height });
    const boxes = q('rect', svg).map(r => ({ b: r.getBoundingClientRect(), zone: r.classList.contains('zone') })).filter(x => x.b.width > 0);
    const texts = q('text', svg).map(t => ({ t, b: t.getBoundingClientRect(), on: stepsOf(t) })).filter(x => x.b.width > 0);
    for (const x of texts) {
      const b = x.b, cx = b.left + b.width / 2, cy = b.top + b.height / 2;
      if (b.left < sb.left - 1 || b.right > sb.right + 1 || b.top < sb.top - 1 || b.bottom > sb.bottom + 1) problems.push(where + ': text ' + label(x.t) + ' spills outside the drawing');
      const box = boxes.filter(o => !o.zone && cx > o.b.left && cx < o.b.right && cy > o.b.top && cy < o.b.bottom)
        .sort((p, r) => p.b.width * p.b.height - r.b.width * r.b.height)[0];
      if (box) {
        if (b.left < box.b.left + 4 || b.right > box.b.right - 4 || b.top < box.b.top - 0.5 || b.bottom > box.b.bottom + 0.5)
          problems.push(where + ': text ' + label(x.t) + ' does not fit inside its box');
      } else {
        const hit = boxes.find(o => { if (o.zone) return false; const [ix, iy] = cross(b, o.b); return ix > 2 && iy > 2; });
        if (hit) problems.push(where + ': text ' + label(x.t) + ' crosses a box it is not inside');
      }
    }
    for (let i = 0; i < texts.length; i++) for (let j = i + 1; j < texts.length; j++) {
      if (!together(texts[i].on, texts[j].on)) continue;
      const [ix, iy] = cross(texts[i].b, texts[j].b);
      if (ix > 1 && iy > 2) problems.push(where + ': texts ' + label(texts[i].t) + ' and ' + label(texts[j].t) + ' overlap');
    }
  });
  return { problems, shots, count: shots.length };
})()`;

await send('Emulation.setDeviceMetricsOverride', { width: 1360, height: 900, deviceScaleFactor: 1, mobile: false });

const results = [];
for (const file of pages) {
  errors.length = 0;
  const url = 'file:///' + file.replace(/\\/g, '/').split('/').map(encodeURIComponent).join('/').replace(/^file:\/\/\/([A-Za-z])%3A/, 'file:///$1:');
  await send('Page.navigate', { url });
  await sleep(1200);
  const page = path.relative(ROOT, file).replace(/\\/g, '/');
  const dres = await send('Runtime.evaluate', { expression: DIAGRAMS, returnByValue: true });
  const diag = dres.result?.result?.value || { problems: ['the diagrams could not be measured: ' + (dres.result?.exceptionDetails?.exception?.description || 'unknown error')], shots: [], count: 0 };
  if (shotsDir) {
    await sleep(450);   // let the steppers' fade (0.3 s) finish, so every step shows fully lit
    const slug = (/\/(\d\d) - /.exec('/' + page) || [null, 'hub'])[1];
    for (const s of diag.shots) {
      // scroll the diagram into view first: drawing a long page beyond the window is slow and can time out
      await send('Runtime.evaluate', { expression: `window.scrollTo(0, ${Math.max(0, Math.floor(s.y) - 40)})` });
      await sleep(120);
      const clip = { x: Math.max(0, Math.floor(s.x) - 16), y: Math.floor(s.y) - 8, width: Math.ceil(s.w) + 32, height: Math.ceil(s.h) + 16, scale: 1 };
      let shot = await send('Page.captureScreenshot', { format: 'png', clip }, 15000);
      if (shot.timedOut) { await send('Page.bringToFront'); await sleep(200); shot = await send('Page.captureScreenshot', { format: 'png', clip }, 15000); }
      if (shot.timedOut) console.log(`        note: no picture of diagram ${s.n} (the browser did not answer in time)`);
      if (shot.result?.data) fs.writeFileSync(path.join(shotsDir, `${slug}-${String(s.n).padStart(2, '0')}.png`), Buffer.from(shot.result.data, 'base64'));
    }
  }
  const res = await send('Runtime.evaluate', { expression: PROBE, awaitPromise: true, returnByValue: true });
  if (res.timedOut || dres.timedOut) errors.push('the browser did not answer within 60 seconds');
  const probe = res.result?.result?.value;
  const problems = probe ? [...probe.problems] : ['the page could not be checked: ' + (res.result?.exceptionDetails?.exception?.description || 'unknown error')];
  problems.push(...diag.problems);
  problems.push(...[...new Set(errors)].map((e) => 'script error: ' + String(e).split('\n')[0]));
  results.push({ page, ok: problems.length === 0, problems, sections: probe?.sections ?? 0,
    decisions: probe?.decisions ?? 0, taskCards: probe?.taskCards ?? 0, diagrams: diag.count });
  console.log(`${problems.length ? 'FAIL' : 'ok  '}  ${page}${problems.length ? '\n        ' + problems.join('\n        ') : ''}`);
}

ws.close();
proc.kill();
await sleep(500);
try { fs.rmSync(profile, { recursive: true, force: true }); } catch { /* the browser may still hold a file; it is in %TEMP% */ }

const failed = results.filter((r) => !r.ok).length;
const summary = { browser: path.basename(browser), pages: results.length, failed, results };
if (jsonOut) fs.writeFileSync(jsonOut, JSON.stringify(summary, null, 2));
console.log(`\n${results.length} pages checked, ${failed} with problems.`);
process.exit(failed ? 1 : 0);
