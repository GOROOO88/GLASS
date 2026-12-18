import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import vm from "node:vm";

const source = await readFile(new URL("../sw.js", import.meta.url), "utf8");
const basicResponse = (body, status = 200, type = "basic") => ({ ok: status >= 200 && status < 300, status, type, text: async () => body, clone() { return this; } });

function createWorker({ fetchImpl, initialCache = new Map() }) {
  const listeners = {};
  const entries = new Map(initialCache);
  const writes = [];
  const deleted = [];
  const cache = {
    async match(key) {
      const normalized = typeof key === "string" ? key : key.url;
      return entries.get(normalized) || null;
    },
    async put(key, value) {
      const normalized = typeof key === "string" ? key : key.url;
      writes.push(normalized);
      entries.set(normalized, value);
    },
    async addAll() {}
  };
  const sandbox = {
    self: {
      location: { origin: "https://glass.test" },
      addEventListener(name, listener) { listeners[name] = listener; },
      clients: { claim: async () => {} },
      skipWaiting: async () => {}
    },
    caches: {
      open: async () => cache,
      keys: async () => ["glass-shell-v3", "glass-shell-v4", "glass-shell-desktop-v5", "glass-shell-desktop-v6", "glass-shell-desktop-v7", "other-app-cache"],
      delete: async key => { deleted.push(key); return true; }
    },
    fetch: fetchImpl,
    URL,
    Response,
    console
  };
  vm.runInNewContext(source, sandbox);
  return {
    listeners,
    writes,
    deleted,
    entries,
    async request(request) {
      let pending = null;
      listeners.fetch({ request, respondWith(value) { pending = value; } });
      return pending ? await pending : null;
    }
  };
}

test("only same-origin GET shell requests are intercepted", async () => {
  const worker = createWorker({ fetchImpl: async () => new Response("ok") });
  assert.equal(await worker.request({ method: "GET", url: "https://other.test/app.js", mode: "cors" }), null);
  assert.equal(await worker.request({ method: "POST", url: "https://glass.test/app.js", mode: "cors" }), null);
  assert.equal(await worker.request({ method: "GET", url: "https://glass.test/api/data", mode: "cors" }), null);
});

test("successful shell responses are cached", async () => {
  const worker = createWorker({ fetchImpl: async () => basicResponse("fresh", 200) });
  const response = await worker.request({ method: "GET", url: "https://glass.test/app.js", mode: "same-origin" });
  assert.equal(await response.text(), "fresh");
  assert.deepEqual(worker.writes, ["https://glass.test/app.js"]);
});

test("failed HTTP responses are never cached", async () => {
  const worker = createWorker({ fetchImpl: async () => basicResponse("not found", 404) });
  const response = await worker.request({ method: "GET", url: "https://glass.test/missing.css", mode: "same-origin" });
  assert.equal(response.status, 404);
  assert.deepEqual(worker.writes, []);
});

test("offline navigation falls back to the cached app shell", async () => {
  const shell = new Response("<main>GLASS</main>");
  const worker = createWorker({
    fetchImpl: async () => { throw new Error("offline"); },
    initialCache: [["./index.html", shell]]
  });
  const response = await worker.request({ method: "GET", url: "https://glass.test/a-page", mode: "navigate" });
  assert.equal(await response.text(), "<main>GLASS</main>");
});

test("offline missing assets return 503 instead of HTML", async () => {
  const worker = createWorker({
    fetchImpl: async () => { throw new Error("offline"); },
    initialCache: [["./index.html", new Response("<main>GLASS</main>")]]
  });
  const response = await worker.request({ method: "GET", url: "https://glass.test/missing.css", mode: "same-origin" });
  assert.equal(response.status, 503);
  assert.equal(await response.text(), "Offline");
});

test("successful non-basic responses are never cached", async () => {
  const worker = createWorker({ fetchImpl: async () => basicResponse("cross-origin", 200, "cors") });
  const response = await worker.request({ method: "GET", url: "https://glass.test/app.js", mode: "same-origin" });
  assert.equal(await response.text(), "cross-origin");
  assert.deepEqual(worker.writes, []);
});

test("activation removes only old GLASS shell caches", async () => {
  const worker = createWorker({ fetchImpl: async () => basicResponse("ok") });
  let activation;
  worker.listeners.activate({ waitUntil(value) { activation = value; } });
  await activation;
  assert.deepEqual(worker.deleted, ["glass-shell-v3", "glass-shell-v4", "glass-shell-desktop-v5", "glass-shell-desktop-v6", "glass-shell-desktop-v7"]);
});
