import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import vm from "node:vm";

const html = await readFile(new URL('../index.html', import.meta.url), 'utf8');
const css = await readFile(new URL('../design-refresh.css', import.meta.url), 'utf8');
const app = await readFile(new URL('../app.js', import.meta.url), 'utf8');
const manifest = await readFile(new URL('../manifest.webmanifest', import.meta.url), 'utf8');

test('GLASS metadata is descriptive and branded', () => {
  const description = html.match(/<meta name="description" content="([^"]+)"/i)?.[1] ?? '';
  assert.ok(description.length >= 90);
  assert.match(html, /<title>GLASS · Private Browser<\/title>/);
  assert.match(html, /<h1>GLASS<\/h1>/);
});

test('GLASS loads both product stylesheets and the install manifest', () => {
  assert.match(html, /href="\.\/styles\.css\?v=desktop-03"/);
  assert.match(html, /href="\.\/design-refresh\.css\?v=desktop-03"/);
  assert.match(html, /rel="manifest" href="\.\/manifest\.webmanifest"/);
  assert.match(html, /assets\/glass-icon\.svg/);
  assert.match(manifest, /glass-icon\.svg/);
});

test('desktop browser shell exposes navigation, address bar and tab controls', () => {
  assert.ok(html.includes('class="desktop-rail"'));
  for (const id of ['desktopTabsButton','desktopTabsButtonTop','desktopNewTabButton','desktopTabStrip','desktopTabItems','searchForm','searchInput','backButton','forwardButton','appDialog','dialogContent']) {
    assert.ok(html.includes(`id="${id}"`), `missing browser control: ${id}`);
  }
  assert.match(css, /@media\s*\(min-width:\s*1000px\)/);
  assert.match(css, /\.desktop-rail/);
  assert.match(css, /\.browser-toolbar/);
  assert.match(css, /\.desktop-tab-entry/);
  assert.match(css, /\.recent-item/);
});

test('desktop searches open external sites in a separate browser tab', () => {
  assert.match(app, /window\.open\(url,"_blank"\)/);
  assert.match(app, /window\.matchMedia\("\(min-width: 1000px\)"\)/);
  assert.match(app, /key==="l"/);
  assert.match(app, /key==="t"/);
  assert.match(app, /key==="e"/);
  assert.match(app, /key==="t"&&event.shiftKey/);
  assert.match(app, /data-desktop-open/);
  assert.match(app, /data-desktop-close/);
  assert.match(app, /function restoreClosedTab/);
  assert.match(app, /function renderMenuPanel/);
  assert.match(app, /const glassOriginalMenuPanel=renderMenuPanel/);
  assert.match(app, /glass-recent-closed/);
  assert.match(app, /if\(!glassPrivateMode\)glassPrivateTabs=\[\]/);
  assert.match(app, /\$\("#desktopTabsButton"\)\.addEventListener\("click",\(\)=>listPanel\("tabs"\)\)/);
});

test('refresh stylesheet preserves keyboard and reduced-motion support', () => {
  assert.match(css, /:focus-visible/);
  assert.match(css, /prefers-reduced-motion:\s*reduce/);
  assert.match(css, /prefers-reduced-transparency:\s*reduce/);
});

test('tab host labels tolerate malformed saved URLs', () => {
  const helpers = app.match(/function safeHttpUrl\(value\)\s*\{[\s\S]*?\n\}\nfunction safeHostLabel\(value\)\s*\{[\s\S]*?\n\}/)?.[0];
  assert.ok(helpers);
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
