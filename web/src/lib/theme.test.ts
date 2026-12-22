import { readFileSync } from 'node:fs';
import { expect, test } from 'vitest';

type Rgba = [number, number, number, number];
type Mode = 'light' | 'dark';

const css = readFileSync('src/lib/theme.css', 'utf8');
const [lightCss, darkCss = ''] = css.split('@media (prefers-color-scheme: dark)');
const variables = { light: read(lightCss), dark: { ...read(lightCss), ...read(darkCss) } };

function read(block: string): Record<string, string> {
  return Object.fromEntries(
    [...block.matchAll(/--([\w-]+):\s*(#[0-9a-f]+);/gi)].map(([, name, value]) => [name, value]),
  );
}

function parse(hex: string): Rgba {
  const channel = (at: number) => parseInt(hex.slice(at, at + 2), 16);
  return [channel(1), channel(3), channel(5), hex.length === 9 ? channel(7) / 255 : 1];
}

function color(name: string, mode: Mode): Rgba {
  const value = variables[mode][name];
  if (!value) throw new Error(`Missing color --${name}`);
  return parse(value);
}

function over([r, g, b, a]: Rgba, [br, bg, bb]: Rgba): Rgba {
  const mix = (top: number, bottom: number) => Math.round(top * a + bottom * (1 - a));
  return [mix(r, br), mix(g, bg), mix(b, bb), 1];
}

function luminance([r, g, b]: Rgba): number {
  const linear = (value: number) => {
    const c = value / 255;
    return c <= 0.04045 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b);
}

function ratio(foreground: Rgba, background: Rgba): number {
  const a = luminance(over(foreground, background));
  const b = luminance(background);
  return (Math.max(a, b) + 0.05) / (Math.min(a, b) + 0.05);
}

const pairs: [foreground: string, background: string, minimum: number][] = [
  ['label', 'background', 4.5],
  ['label', 'cell', 4.5],
  ['secondary-label', 'background', 4.5],
  ['secondary-label', 'cell', 4.5],
  ['secondary-label', 'grouped-background', 4.5],
  ['accent-text', 'background', 4.5],
  ['accent-text', 'cell', 4.5],
  ['on-accent', 'accent', 4.5],
  ['destructive-text', 'cell', 4.5],
  ['destructive-text', 'grouped-background', 4.5],
  ['accent', 'background', 3],
  ['accent', 'cell', 3],
  ['field-border', 'grouped-background', 3],
  ['field-border', 'fill', 3],
  ['status-online', 'cell', 3],
  ['destructive', 'cell', 3],
  ['secondary-label', 'fill', 4.5],
];

test.each<Mode>(['light', 'dark'])('text pairs meet AA in %s', (mode) => {
  for (const [foreground, background, minimum] of pairs) {
    expect(
      ratio(color(foreground, mode), color(background, mode)),
      `${foreground} on ${background}`,
    ).toBeGreaterThanOrEqual(minimum);
  }
});

test.each<Mode>(['light', 'dark'])('tinted buttons meet AA in %s', (mode) => {
  for (const page of ['grouped-background', 'cell']) {
    const fill = over(color('fill', mode), color(page, mode));
    expect(ratio(color('accent-text', mode), fill), page).toBeGreaterThanOrEqual(4.5);
  }
});

test.each<Mode>(['light', 'dark'])('progress cards meet AA over a white cover in %s', (mode) => {
  const scrim = over(color('card-scrim', mode), parse('#ffffff'));
  expect(ratio(color('card-text', mode), scrim)).toBeGreaterThanOrEqual(4.5);
});

test.each<[Mode, string]>([
  ['light', '#000000'],
  ['dark', '#ffffff'],
])('the tab bar meets AA over any page in %s', (mode, page) => {
  const bar = over(color('tab-bar', mode), parse(page));
  const selected = over(color('tab-bar-selected', mode), bar);
  expect(ratio(color('secondary-label', mode), bar)).toBeGreaterThanOrEqual(4.5);
  expect(ratio(color('accent-text', mode), selected)).toBeGreaterThanOrEqual(4.5);
});
