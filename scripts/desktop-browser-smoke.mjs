import assert from "node:assert/strict";
import { chromium } from "playwright";

const browser = await chromium.launch({ headless: true });
const page = await browser.newPage({ viewport: { width: 1440, height: 900 } });
const pageErrors = [];

page.on("pageerror", error => pageErrors.push(error.stack || error.message));
await page.addInitScript(() => {
  window.__glassOpened = [];
  window.open = (url, target) => {
    window.__glassOpened.push({ url: String(url), target });
    return { set opener(value) { window.__glassOpenerCleared = value === null; } };
  };
});

try {
  await page.goto("http://127.0.0.1:4173/", { waitUntil: "domcontentloaded" });
  await page.locator("#searchInput").waitFor();

  // Desktop layout: persistent rail, tab strip, and address toolbar.
  assert.equal(await page.locator(".desktop-rail").isVisible(), true, "desktop rail visible");
  assert.equal(await page.locator(".desktop-tab-strip").isVisible(), true, "desktop tabs visible");
  assert.equal(await page.locator("#searchInput").isVisible(), true, "desktop address field visible");
  assert.equal(await page.locator(".mobile-dock").isVisible(), false, "mobile dock hidden on desktop");
  let overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  assert.ok(overflow <= 1, `desktop horizontal overflow: ${overflow}px`);

  // Keyboard navigation.
  await page.keyboard.press("Control+L");
  assert.equal(await page.evaluate(() => document.activeElement?.id), "searchInput");
  await page.locator("#searchInput").fill("stale text");
  await page.keyboard.press("Control+T");
  assert.equal(await page.locator("#searchInput").inputValue(), "");
  await page.locator("#desktopTabsButton").click();
  const dialogOpen = await page.locator("#appDialog").evaluate(element => element.open);
  assert.equal(dialogOpen, true, `tab manager did not open; page errors: ${pageErrors.join(" | ")}`);
  await page.keyboard.press("Escape");
  await page.evaluate(() => document.dispatchEvent(new KeyboardEvent("keydown", { key: "E", ctrlKey: true, shiftKey: true, bubbles: true, cancelable: true })));
  await page.locator("#appDialog[open]").waitFor();
  await page.keyboard.press("Escape");

  // A desktop search opens a separate host-browser tab and clears opener access.
  await page.locator("#searchInput").fill("https://example.com");
  await page.locator("#searchForm button[type=submit]").click();
  const opened = await page.evaluate(() => window.__glassOpened[0] || null);
  assert.equal(opened?.url, "https://example.com");
  assert.equal(opened?.target, "_blank");
  assert.equal(await page.evaluate(() => window.__glassOpenerCleared), true);
  await page.locator("#desktopTabsButton").click();
  await page.locator("[data-open]").first().click();
  const reopened = await page.evaluate(() => window.__glassOpened[1] || null);
  assert.equal(reopened?.url, "https://example.com/");
  assert.equal(await page.evaluate(() => window.__glassOpenerCleared), true);
  await page.keyboard.press("Escape");

  // The desktop strip mirrors saved tabs and supports close / restore shortcuts.
  assert.equal(await page.locator(".desktop-tab-entry").count(), 1);
  await page.locator("[data-desktop-close]").first().click();
  assert.equal(await page.locator(".desktop-tab-entry").count(), 0);
  assert.equal(await page.evaluate(() => JSON.parse(localStorage.getItem("glass-recent-closed") || "[]").length), 1);
  await page.keyboard.press("Control+Shift+T");
  assert.equal(await page.locator(".desktop-tab-entry").count(), 1);
  assert.equal(await page.evaluate(() => JSON.parse(localStorage.getItem("glass-recent-closed") || "[]").length), 0);
  await page.keyboard.press("Control+1");
  const shortcutOpen = await page.evaluate(() => window.__glassOpened[3] || null);
  assert.equal(shortcutOpen?.url, "https://example.com/");

  // Private mode keeps its tab list in memory and clears it when the mode exits.
  const historyBeforePrivate = await page.evaluate(() => JSON.parse(localStorage.getItem("glass-history") || "[]").length);
  await page.locator("#menuButton").click();
  await page.locator("#togglePrivateMode").click();
  assert.equal(await page.locator("body").evaluate(el => el.classList.contains("private-mode")), true);
  await page.locator("#searchInput").fill("https://private.example");
  await page.locator("#searchForm button[type=submit]").click();
  assert.equal(await page.evaluate(() => JSON.parse(localStorage.getItem("glass-history") || "[]").length), historyBeforePrivate);
  assert.equal(await page.evaluate(() => JSON.parse(localStorage.getItem("glass-tabs") || "[]").some(item => item.url.includes("private.example"))), false);
  await page.locator("#menuButton").click();
  await page.locator("#togglePrivateMode").click();
  assert.equal(await page.locator("body").evaluate(el => el.classList.contains("private-mode")), false);
  assert.equal(await page.locator(".desktop-tab-entry").count(), 1);

  // Tablet and phone breakpoints retain the compact dock without horizontal overflow.
  await page.setViewportSize({ width: 768, height: 900 });
  assert.equal(await page.locator(".desktop-rail").isVisible(), false, "tablet rail hidden");
  assert.equal(await page.locator(".mobile-dock").isVisible(), true, "tablet dock visible");
  overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  assert.ok(overflow <= 1, `tablet horizontal overflow: ${overflow}px`);

  await page.setViewportSize({ width: 390, height: 844 });
  assert.equal(await page.locator(".desktop-rail").isVisible(), false, "phone rail hidden");
  assert.equal(await page.locator(".mobile-dock").isVisible(), true, "phone dock visible");
  const columns = await page.locator(".home-tab-groups").evaluate(el => getComputedStyle(el).gridTemplateColumns.split(" ").length);
  assert.equal(columns, 1, "phone workspace cards stack in one column");
  overflow = await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
  assert.ok(overflow <= 1, `phone horizontal overflow: ${overflow}px`);

  assert.deepEqual(pageErrors, [], "no uncaught page errors");
  console.log("GLASS desktop, tablet, phone, keyboard, and external-tab checks passed.");
} finally {
  await browser.close();
}
