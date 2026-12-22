import { expect, test } from 'vitest';
import { renderMarkdown } from './markdown.ts';

test('markdown never runs HTML or scripts', () => {
  const html = renderMarkdown('<img src=x onerror=alert(1)> [a](javascript:alert(1)) **b**');
  expect(html).not.toContain('<img');
  expect(html).not.toContain('href="javascript:');
  expect(html).toContain('<strong>b</strong>');
});

test('review links open outside the page', () => {
  expect(renderMarkdown('[a](https://example.com)')).toContain(
    'target="_blank" rel="noopener noreferrer"',
  );
});
