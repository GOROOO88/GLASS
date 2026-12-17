import test from "node:test";
import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";

const settings = await readFile(new URL("../GLASS-iOS/App/BrowserSettings.swift", import.meta.url), "utf8");
const view = await readFile(new URL("../GLASS-iOS/App/BrowserSettingsView.swift", import.meta.url), "utf8");
const store = await readFile(new URL("../GLASS-iOS/App/BrowserStore.swift", import.meta.url), "utf8");

test("global camera and microphone requests default to denied", () => {
  assert.match(settings, /var cameraAllowed\s*=\s*false/);
  assert.match(settings, /var microphoneAllowed\s*=\s*false/);
});

test("new per-site grants start disabled", () => {
  assert.match(view, /setSitePermission\(domain: permissionDomain, camera: false, microphone: false\)/);
});

test("missing per-site permission values never fall back to allowed", () => {
  assert.match(view, /cameraAllowed\s*\?\?\s*false/);
  assert.match(view, /microphoneAllowed\s*\?\?\s*false/);
  assert.doesNotMatch(view, /cameraAllowed\s*\?\?\s*true/);
  assert.doesNotMatch(view, /microphoneAllowed\s*\?\?\s*true/);
});

test("one-time migration revokes implicit media grants from existing installs", () => {
  assert.match(store, /glass\.ios\.mediaPermissions\.safeDefaults\.v1/);
  assert.match(store, /settings\.cameraAllowed\s*=\s*false/);
  assert.match(store, /settings\.microphoneAllowed\s*=\s*false/);
  assert.match(store, /safePermission\.cameraAllowed\s*=\s*false/);
  assert.match(store, /safePermission\.microphoneAllowed\s*=\s*false/);
});

test("settings explain that old saved media grants are reset", () => {
  assert.match(view, /После обновления сохранённые разрешения сброшены/);
});
