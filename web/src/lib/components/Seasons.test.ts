import { fireEvent, render, screen, waitFor, within } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { tick } from 'svelte';
import { expect, test, vi } from 'vitest';
import { today } from '#lib/format.ts';
import type { Episode } from '#lib/types.ts';
import { deferred, episode, fakeApi, problem, season } from '../../test/fakeApi.ts';
import Seasons from './Seasons.svelte';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const episodes = [
  episode({ watchedOn: '2026-08-01', note: 'Pilot' }),
  episode({ episodeNumber: 2, name: 'Half Loop' }),
  episode({ episodeNumber: 3, name: 'In Perpetuity' }),
];
const seasonsRoute = 'GET /api/library/entry-1/seasons';
const episodesRoute = 'GET /api/library/entry-1/seasons/1';
const mark = (number: number) => `PUT /api/library/entry-1/episodes/1/${number}`;
const unmark = (number: number) => `DELETE /api/library/entry-1/episodes/1/${number}`;
const base = {
  [seasonsRoute]: [season({ watchedCount: 1, episodeCount: 3 })],
  [episodesRoute]: episodes,
};

const watched = (title: string) => screen.findByRole('checkbox', { name: `Watched ${title}` });
const count = () => screen.getByRole('option', { name: /^Season 1/ }).textContent;

async function showSeason(routes: Parameters<typeof fakeApi>[0] = {}) {
  const api = fakeApi({ ...base, ...routes });
  render(Seasons, { props: { entryId: 'entry-1' } });
  await screen.findByRole('option', { name: /^Season 1/ });
  await userEvent.selectOptions(screen.getByLabelText('Season'), '1');
  await watched('1. Good News About Hell');
  return api;
}

async function openEditor(title: string) {
  await userEvent.click(screen.getByRole('button', { name: `Edit note and date for ${title}` }));
  return within(screen.getByRole('dialog', { name: title }));
}

test('lists seasons with watched counts', async () => {
  fakeApi({ [seasonsRoute]: [season()] });
  render(Seasons, { props: { entryId: 'entry-1' } });
  expect(await screen.findByRole('option', { name: 'Season 1 · 3/9 watched' })).toBeInTheDocument();
  expect(screen.getByLabelText('Season')).toHaveDisplayValue('Choose a season');
  expect(screen.queryByRole('button', { name: 'Mark season watched' })).not.toBeInTheDocument();
});

test('marks an episode watched today', async () => {
  const { calls } = await showSeason({
    [episodesRoute]: [episodes[0], { ...episodes[1], note: 'Kept' }],
    [mark(2)]: undefined,
  });
  await userEvent.click(await watched('2. Half Loop'));
  await waitFor(() => expect(count()).toBe('Season 1 · 2/3 watched'));
  expect(calls.at(-1)).toEqual({ route: mark(2), body: { watchedOn: today(), note: 'Kept' } });
  expect(await watched('2. Half Loop')).toBeChecked();
});

test('unmarks an episode', async () => {
  await showSeason({ [unmark(1)]: undefined });
  await userEvent.click(await watched('1. Good News About Hell'));
  await waitFor(() => expect(count()).toBe('Season 1 · 0/3 watched'));
  expect(await watched('1. Good News About Hell')).not.toBeChecked();
});

test('an episode waits for its save', async () => {
  const answer = deferred<undefined>();
  await showSeason({ [mark(2)]: () => answer.promise });
  await userEvent.click(await watched('2. Half Loop'));
  expect(await watched('2. Half Loop')).toBeDisabled();
  expect(await watched('3. In Perpetuity')).toBeEnabled();
  answer.resolve(undefined);
  await waitFor(async () => expect(await watched('2. Half Loop')).toBeEnabled());
});

test('puts the switch back when saving fails', async () => {
  await showSeason({ [mark(2)]: problem(500, 'Broken.') });
  await userEvent.click(await watched('2. Half Loop'));
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(await watched('2. Half Loop')).not.toBeChecked();
  expect(count()).toBe('Season 1 · 1/3 watched');
});

test('ignores episodes of a season you left', async () => {
  const late = deferred<Episode[]>();
  fakeApi({
    [seasonsRoute]: [season(), season({ seasonNumber: 2, name: 'Season 2' })],
    [episodesRoute]: () => late.promise,
    'GET /api/library/entry-1/seasons/2': [episode({ seasonNumber: 2, name: 'Hello, Ms. Cobel' })],
  });
  render(Seasons, { props: { entryId: 'entry-1' } });
  await screen.findByRole('option', { name: /^Season 1/ });
  await userEvent.selectOptions(screen.getByLabelText('Season'), '1');
  await userEvent.selectOptions(screen.getByLabelText('Season'), '2');
  await watched('1. Hello, Ms. Cobel');
  late.resolve(episodes);
  await new Promise((done) => setTimeout(done));
  await tick();
  expect(screen.getAllByRole('checkbox')).toHaveLength(1);
});

test('marks the rest of the season and stops at the first failure', async () => {
  const { calls } = await showSeason({
    [episodesRoute]: [...episodes, episode({ episodeNumber: 4, name: 'The You You Are' })],
    [mark(2)]: undefined,
    [mark(3)]: problem(500, 'Broken.'),
  });
  await userEvent.click(screen.getByRole('button', { name: 'Mark season watched' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(calls.slice(2).map(({ route }) => route)).toEqual([mark(2), mark(3)]);
  expect(count()).toBe('Season 1 · 2/3 watched');
  expect(await watched('2. Half Loop')).toBeChecked();
  expect(await watched('3. In Perpetuity')).not.toBeChecked();
});

test('a second click while marking the season sends nothing twice', async () => {
  const answer = deferred<undefined>();
  const { calls } = await showSeason({ [mark(2)]: () => answer.promise, [mark(3)]: undefined });
  const button = screen.getByRole('button', { name: 'Mark season watched' });
  await userEvent.click(button);
  await userEvent.click(button);
  answer.resolve(undefined);
  await waitFor(() => expect(count()).toBe('Season 1 · 3/3 watched'));
  expect(calls.slice(2).map(({ route }) => route)).toEqual([mark(2), mark(3)]);
});

test('saves a date and note', async () => {
  const { calls } = await showSeason({ [mark(2)]: undefined });
  const editor = await openEditor('2. Half Loop');
  await fireEvent.input(editor.getByLabelText('Watched'), { target: { value: '2026-09-01' } });
  await userEvent.type(editor.getByLabelText('Note'), 'Nice');
  await userEvent.click(editor.getByRole('button', { name: 'Save' }));
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  expect(calls.at(-1)?.body).toEqual({ watchedOn: '2026-09-01', note: 'Nice' });
  expect(await watched('2. Half Loop')).toBeChecked();
  expect(screen.getByText('Nice')).toBeInTheDocument();
  expect(count()).toBe('Season 1 · 2/3 watched');
});

test('a blank note is removed and the count stays', async () => {
  const { calls } = await showSeason({ [mark(1)]: undefined });
  const editor = await openEditor('1. Good News About Hell');
  expect(editor.getByLabelText('Watched')).toHaveValue('2026-08-01');
  await userEvent.clear(editor.getByLabelText('Note'));
  await userEvent.type(editor.getByLabelText('Note'), '  ');
  await userEvent.click(editor.getByRole('button', { name: 'Save' }));
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
  expect(calls.at(-1)?.body).toEqual({ watchedOn: '2026-08-01', note: null });
  expect(count()).toBe('Season 1 · 1/3 watched');
});

test('starts the date at today for an unwatched episode', async () => {
  await showSeason();
  const editor = await openEditor('2. Half Loop');
  expect(editor.getByLabelText('Watched')).toHaveValue(today());
  expect(editor.getByLabelText('Watched')).toBeRequired();
});

test('a failed note stays in the editor', async () => {
  await showSeason({ [mark(2)]: problem(500, 'Broken.') });
  const editor = await openEditor('2. Half Loop');
  await userEvent.type(editor.getByLabelText('Note'), 'Nice');
  await userEvent.click(editor.getByRole('button', { name: 'Save' }));
  expect(await editor.findByRole('alert')).toHaveTextContent('Broken.');
  expect(editor.getByLabelText('Note')).toHaveValue('Nice');
});

test('shows an error when seasons fail to load', async () => {
  fakeApi({ [seasonsRoute]: problem(502, 'The catalog is unavailable. Try again later.') });
  render(Seasons, { props: { entryId: 'entry-1' } });
  expect(await screen.findByRole('alert')).toHaveTextContent('The catalog is unavailable.');
});
