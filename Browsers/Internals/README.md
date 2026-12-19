# How a browser works

A guide to what happens inside a web browser, from typing an address to pixels on the screen, and how to look inside it
yourself. The diagrams are below, right on GitHub. The full text is the Word file,
[`browser-internals-guide.docx`](browser-internals-guide.docx): GitHub can't preview it, so download it and open it in Word.

| Section | What it covers |
|---|---|
| 1–2 | Why a developer should understand browsers; the browser's main parts, its processes (Chromium) and how they talk to each other |
| 3 | The network stack: DNS, TCP and TLS, HTTP/2 and HTTP/3, caching |
| 4 | The rendering pipeline: from HTML to pixels |
| 5 | The JavaScript engine and the event loop |
| 6 | Browser APIs and the web platform |
| 7 | DevTools and the DevTools Protocol |
| 8 | Changing what the browser does: extension APIs, content scripts, building Chromium, tracing |
| 9 | Security architecture |
| 10 | Practical projects, and where to learn more |

## The diagrams

### 1. The browser at a glance

![The browser's main parts](diagram1_high_level.png)

### 2. Many processes, one browser

![The browser's processes](diagram2_multiprocess.png)

### 3. The network stack

![From a request to a response](diagram3_network.png)

### 4. The rendering pipeline

![From HTML to pixels](diagram4_rendering.png)

### 5. The JavaScript engine

![Inside the JavaScript engine](diagram5_js_engine.png)

### 6. The event loop

![The event loop](diagram6_event_loop.png)

### 7. DevTools

![DevTools and the DevTools Protocol](diagram7_devtools.png)

### 8. Changing what the browser does

![The layers where a browser can be changed](diagram8_manipulation.png)

---
© 2026 Miryasha Asgharpour. Shared under [CC BY-NC 4.0](../../LICENSE): share and adapt it with credit, not for money.
