// Opens every built course page in a headless browser (Edge or Chrome), plays every interactive part, and reports
// anything broken. Uses a throwaway browser profile, so the reader's real progress is never touched.
//
//   node skills/tools/check-course-pages.mjs [course folder] [--json out.json]
//
// A page FAILS when: a script error or console error happens; a quiz is on it (the course has none, on purpose);
// a decision does not have exactly two options; a sorting game has an item with no matching bin; a link placeholder
// ({{...}}) was left unbuilt; an image does not load; a module page has no "Mark this module done" button.
// Exit code: 0 when every page passes, 1 otherwise, 2 when no browser could be started.
// Needs Node 22 or newer (built-in fetch and WebSocket).

import { spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const args = process.argv.slice(2);
const jsonAt = args.indexOf('--json');
const jsonOut = jsonAt >= 0 ? args[jsonAt + 1] : null;
const positional = args.filter((a, i) => !a.startsWith('--') && (jsonAt < 0 || i !== jsonAt + 1));
const ROOT = path.resolve(positional[0] || path.join(here, '..', '..'));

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

const PORT = 9300 + Math.floor(Math.random() * 90);
const profile = fs.mkdtempSync(path.join(os.tmpdir(), 'course-check-'));
const proc = spawn(browser, ['--headless=new', '--disable-gpu', '--no-first-run', `--remote-debugging-port=${PORT}`,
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
const send = (method, params = {}) => new Promise((r) => { const i = ++seq; waiting.set(i, r); ws.send(JSON.stringify({ id: i, method, params })); });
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

const results = [];
for (const file of pages) {
  errors.length = 0;
  const url = 'file:///' + file.replace(/\\/g, '/').split('/').map(encodeURIComponent).join('/').replace(/^file:\/\/\/([A-Za-z])%3A/, 'file:///$1:');
  await send('Page.navigate', { url });
  await sleep(1200);
  const res = await send('Runtime.evaluate', { expression: PROBE, awaitPromise: true, returnByValue: true });
  const probe = res.result?.result?.value;
  const page = path.relative(ROOT, file).replace(/\\/g, '/');
  const problems = probe ? [...probe.problems] : ['the page could not be checked: ' + (res.result?.exceptionDetails?.exception?.description || 'unknown error')];
  problems.push(...[...new Set(errors)].map((e) => 'script error: ' + String(e).split('\n')[0]));
  results.push({ page, ok: problems.length === 0, problems, sections: probe?.sections ?? 0,
    decisions: probe?.decisions ?? 0, taskCards: probe?.taskCards ?? 0 });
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
