import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import vm from "node:vm";

const html = await readFile(new URL('../index.html', import.meta.url), 'utf8');
const css = await readFile(new URL('../design-refresh.css', import.meta.url), 'utf8');
const app = await readFile(new URL('../app.js', import.meta.url), 'utf8');

test('GLASS landing metadata is descriptive and branded', () => {
  const description = html.match(/<meta name="description" content="([^"]+)"/i)?.[1] ?? '';
  assert.ok(description.length >= 90, 'description should explain the product, not repeat the slogan');
  assert.match(html, /<title>GLASS · Private Browser<\/title>/);
});

test('GLASS landing exposes a semantic page heading', () => {
  assert.match(html, /<h1 class="sr-only">GLASS — приватный браузер для iPhone<\/h1>/);
});

test('GLASS loads the refresh stylesheet', () => {
  assert.match(html, /<link rel="stylesheet" href="\.\/design-refresh\.css">/);
});

test('refresh stylesheet preserves keyboard and reduced-motion support', () => {
  assert.match(css, /:focus-visible/);
  assert.match(css, /prefers-reduced-motion:\s*reduce/);
  assert.match(css, /\.sr-only/);
});

test('tab host labels tolerate malformed saved URLs', () => {
  const helpers = app.match(/function safeHttpUrl\(value\)\s*\{[\s\S]*?\n\}\nfunction safeHostLabel\(value\)\s*\{[\s\S]*?\n\}/)?.[0];
  assert.ok(helpers, 'safe URL helpers should be defined');
  const safeHostLabel = vm.runInNewContext(helpers + '; safeHostLabel', { URL });
  assert.equal(safeHostLabel('https://www.example.com/path'), 'E');
  assert.equal(safeHostLabel('not a url'), '?');
});

test('history and saved pages expose safe open actions', () => {
  assert.match(app, /data-open-url/);
  assert.match(app, /function safeHttpUrl\(value\)/);
  assert.match(app, /function readList\(key\)/);
  assert.match(app, /readList\("glass-tabs"\)/);
  assert.match(app, /readList\("glass-saved"\)/);
  assert.match(app, /data-save=/);
  assert.match(css, /\.tab-card-actions \.tab-open\[data-save\]/);
  assert.match(css, /\.row-remove\[data-open-url\]/);
});
