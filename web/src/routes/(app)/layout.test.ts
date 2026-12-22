import { render, screen, within } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { createRawSnippet } from 'svelte';
import { afterEach, beforeEach, expect, test, vi } from 'vitest';
import { goto } from '$app/navigation';
import { version } from '../../../package.json';
import { fakeApi } from '../../test/fakeApi.ts';
import { visit } from '../../test/mocks.svelte.ts';
import Shell from './+layout.svelte';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));
vi.mock('$app/state', () => import('../../test/mocks.svelte.ts'));

const healthy = () => new Response('Healthy');
const children = createRawSnippet(() => ({ render: () => '<p>Page</p>' }));
const showShell = () => render(Shell, { props: { children } as never });

beforeEach(() => {
  vi.mocked(goto).mockClear();
  visit('/');
});
afterEach(() => vi.useRealTimers());

test.each([
  ['/', 'Home', 'Home'],
  ['/search', 'Search', 'Search'],
  ['/library/tv', 'TV', 'Library'],
  ['/library/tv/1', 'TV', 'Library'],
])('marks the current page at %s', (path, sidebarLink, tab) => {
  fakeApi({ 'GET /health': healthy });
  visit(path);
  showShell();
  const current = (name: string) =>
    within(screen.getByRole('navigation', { name }))
      .getAllByRole('link')
      .filter((link) => link.getAttribute('aria-current') === 'page')
      .map((link) => link.textContent.trim());
  expect(current('Main')).toEqual([sidebarLink]);
  expect(current('Tabs')).toEqual([tab]);
});

test('shows the connection status', async () => {
  fakeApi({ 'GET /health': healthy });
  const { unmount } = showShell();
  expect(screen.getByRole('status')).toHaveTextContent('Checking…');
  expect(await screen.findByText('Connected')).toBeInTheDocument();
  unmount();
  fakeApi({ 'GET /health': new Response('Unhealthy', { status: 503 }) });
  showShell();
  expect(await screen.findByText('API unavailable')).toBeInTheDocument();
});

test('checks the connection every 30 seconds and stops when you leave', async () => {
  vi.useFakeTimers();
  const { calls } = fakeApi({ 'GET /health': healthy });
  const { unmount } = showShell();
  await vi.advanceTimersByTimeAsync(29_000);
  expect(calls).toHaveLength(1);
  await vi.advanceTimersByTimeAsync(1_000);
  expect(calls).toHaveLength(2);
  unmount();
  await vi.advanceTimersByTimeAsync(60_000);
  expect(calls).toHaveLength(2);
});

async function choose(item: string) {
  await userEvent.click(screen.getByText('Account'));
  await userEvent.click(screen.getByRole('button', { name: item }));
}

test('logs out', async () => {
  const { calls } = fakeApi({
    'GET /health': healthy,
    'POST /api/auth/logout': new Response(null),
  });
  showShell();
  await choose('Log out');
  expect(calls.map(({ route }) => route)).toContain('POST /api/auth/logout');
  expect(goto).toHaveBeenCalledExactlyOnceWith('/login');
});

test('stays logged in when logout fails', async () => {
  fakeApi({
    'GET /health': healthy,
    'POST /api/auth/logout': new Response(null, { status: 500 }),
  });
  showShell();
  await choose('Log out');
  expect(await screen.findByRole('alert')).toHaveTextContent('The API returned 500.');
  expect(goto).not.toHaveBeenCalled();
});

test('Escape closes the account menu and returns focus', async () => {
  fakeApi({ 'GET /health': healthy });
  showShell();
  const summary = screen.getByText('Account').closest('summary')!;
  await userEvent.click(summary);
  const menu = summary.parentElement as HTMLDetailsElement;
  expect(menu.open).toBe(true);
  screen.getByRole('button', { name: 'Log out' }).focus();
  await userEvent.keyboard('{Escape}');
  expect(menu.open).toBe(false);
  expect(summary).toHaveFocus();
});

test('About shows the version and every attribution', async () => {
  fakeApi({ 'GET /health': healthy });
  showShell();
  await choose('About MediaTrack');
  const about = within(screen.getByRole('dialog', { name: 'About MediaTrack' }));
  expect(about.getByText(`Version ${version}`)).toBeInTheDocument();
  expect(
    about.getByText(
      'This application uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.',
    ),
  ).toBeInTheDocument();
  expect(
    about.getByText('Book data and cover images come from the Google Books API.'),
  ).toBeInTheDocument();
  expect(
    about.getByText('Game data comes from IGDB (igdb.com), a Twitch company.'),
  ).toBeInTheDocument();
  expect(about.getByRole('img', { name: 'TMDB' })).toBeInTheDocument();
  expect(about.getByRole('img', { name: 'Powered by Google' })).toBeInTheDocument();
});

test('the first link skips to the content', () => {
  fakeApi({ 'GET /health': healthy });
  showShell();
  const [skip] = screen.getAllByRole('link');
  expect(skip).toHaveTextContent('Skip to content');
  expect(screen.getByRole('main')).toHaveAttribute('id', skip.getAttribute('href')!.slice(1));
});
