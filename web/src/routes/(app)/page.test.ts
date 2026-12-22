import { render, screen } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { expect, test, vi } from 'vitest';
import type { Home as HomeData } from '#lib/types.ts';
import { deferred, entry, fakeApi, logEntry, problem } from '../../test/fakeApi.ts';
import Home from './+page.svelte';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const home = (overrides: Partial<HomeData> = {}): HomeData => ({
  inProgress: [],
  recentLogs: [],
  episodeProgress: [],
  ...overrides,
});
const progress = { entryId: 'entry-1', watchedCount: 12, lastSeason: 2, lastEpisode: 3 };
const nothingInProgress =
  "Nothing in progress. Set an item's status to In progress to see it here.";
const nothingLogged = 'No log entries yet. Open an item to log it.';

test.each([
  ['TvShow', 'tv', 'Continue watching', '12 episodes watched · last S2E3'],
  ['Movie', 'movies', 'Continue watching', 'Updated Sep 1'],
  ['Book', 'books', 'Continue reading', 'Updated Sep 1'],
  ['Game', 'games', 'Continue playing', 'Updated Sep 1'],
] as const)('leads with the first %s in progress', async (type, slug, eyebrow, text) => {
  fakeApi({
    'GET /api/home': home({ inProgress: [entry({ item: { type } })], episodeProgress: [progress] }),
  });
  render(Home);
  expect(await screen.findByRole('heading', { name: 'Severance' })).toBeInTheDocument();
  expect(screen.getByText(eyebrow)).toBeInTheDocument();
  expect(screen.getByText(text)).toBeInTheDocument();
  expect(screen.getByRole('link', { name: 'Open Severance' })).toHaveAttribute(
    'href',
    `/library/${slug}/entry-1`,
  );
});

test('lists the other items in progress with episode progress', async () => {
  fakeApi({
    'GET /api/home': home({
      inProgress: [entry(), entry({ id: 'entry-2', item: { title: 'Andor' } })],
      episodeProgress: [{ ...progress, entryId: 'entry-2', watchedCount: 1 }],
    }),
  });
  render(Home);
  const card = await screen.findByRole('link', { name: /Andor/ });
  expect(card).toHaveTextContent('1 episode watched · last S2E3');
  expect(card).toHaveAttribute('href', '/library/tv/entry-2');
  expect(screen.getAllByText('Severance')).toHaveLength(1);
});

test('the row scrolls one card at a time', async () => {
  const scrollBy = vi.fn();
  Element.prototype.scrollBy = scrollBy;
  fakeApi({ 'GET /api/home': home({ inProgress: [entry(), entry({ id: 'entry-2' })] }) });
  render(Home);
  await userEvent.click(await screen.findByRole('button', { name: 'Next in progress item' }));
  await userEvent.click(screen.getByRole('button', { name: 'Previous in progress item' }));
  expect(scrollBy.mock.calls).toEqual([[{ left: 312 }], [{ left: -312 }]]);
});

test('shows no hero or row when nothing is in progress', async () => {
  fakeApi({ 'GET /api/home': home() });
  render(Home);
  expect(await screen.findByText(nothingInProgress)).toBeInTheDocument();
  expect(screen.queryByText(/^Continue/)).not.toBeInTheDocument();
  expect(screen.queryByRole('heading', { name: 'In progress' })).not.toBeInTheDocument();
});

test('one item in progress needs no row', async () => {
  fakeApi({ 'GET /api/home': home({ inProgress: [entry()] }) });
  render(Home);
  await screen.findByText('Continue watching');
  expect(screen.queryByRole('heading', { name: 'In progress' })).not.toBeInTheDocument();
  expect(screen.queryByText(nothingInProgress)).not.toBeInTheDocument();
});

test('shows recent logs', async () => {
  const log = logEntry({ overallStars: 4, finishedOn: '2026-09-03', review: 'Great *cast*' });
  fakeApi({
    'GET /api/home': home({ recentLogs: [{ entry: entry({ item: { type: 'Movie' } }), log }] }),
  });
  render(Home);
  const row = await screen.findByRole('link', { name: /Severance/ });
  expect(row).toHaveTextContent('Movie · ★ 4.0 · Sep 3');
  expect(row).toHaveTextContent('Great *cast*');
  expect(row).toHaveAttribute('href', '/library/movies/entry-1');
  expect(screen.queryByText(nothingLogged)).not.toBeInTheDocument();
});

test('says when nothing is logged', async () => {
  fakeApi({ 'GET /api/home': home() });
  render(Home);
  expect(await screen.findByText(nothingLogged)).toBeInTheDocument();
});

test('never shows a spoiler review', async () => {
  const log = logEntry({ containsSpoilers: true, review: 'The butler did it' });
  fakeApi({ 'GET /api/home': home({ recentLogs: [{ entry: entry(), log }] }) });
  render(Home);
  expect(await screen.findByText('Review hidden: contains spoilers')).toBeInTheDocument();
  expect(document.documentElement.innerHTML).not.toContain('The butler did it');
});

test('a spoiler log without a review hides nothing', async () => {
  const log = logEntry({ containsSpoilers: true });
  fakeApi({ 'GET /api/home': home({ recentLogs: [{ entry: entry(), log }] }) });
  render(Home);
  await screen.findByRole('link', { name: /Severance/ });
  expect(screen.queryByText(/Review hidden/)).not.toBeInTheDocument();
});

test('shows the API error', async () => {
  const answer = deferred<Response>();
  fakeApi({ 'GET /api/home': () => answer.promise });
  render(Home);
  expect(screen.queryByText(nothingInProgress)).not.toBeInTheDocument();
  answer.resolve(problem(500, 'Broken.'));
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(screen.queryByText(nothingInProgress)).not.toBeInTheDocument();
  expect(screen.queryByText(nothingLogged)).not.toBeInTheDocument();
});
