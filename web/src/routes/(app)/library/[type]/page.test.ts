import { render, screen } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { tick } from 'svelte';
import { expect, test, vi } from 'vitest';
import type { LibraryEntry } from '#lib/types.ts';
import { deferred, entry, fakeApi, problem } from '../../../../test/fakeApi.ts';
import { load } from './+layout.ts';
import Library from './+page.svelte';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const shows = [
  entry({ id: 'old', updatedAt: '2026-08-01T00:00:00Z', item: { title: 'andor' } }),
  entry({ id: 'new', updatedAt: '2026-09-01T00:00:00Z' }),
  entry({
    id: 'middle',
    status: 'Planned',
    updatedAt: '2026-08-15T00:00:00Z',
    item: { title: 'Bluey', year: null },
  }),
];
const tvRoute = 'GET /api/library?type=TvShow';
const movieRoute = 'GET /api/library?type=Movie';

const showLibrary = (type = 'tv') => render(Library, { props: { params: { type } } as never });

const titles = () => screen.queryAllByRole('heading', { level: 2 }).map((h) => h.textContent);

test('lists covers with title and meta, newest first', async () => {
  fakeApi({ [tvRoute]: shows });
  showLibrary();
  expect(await screen.findByRole('link', { name: 'Severance, 2022, In progress' })).toHaveAttribute(
    'href',
    '/library/tv/new',
  );
  expect(screen.getByRole('heading', { level: 1, name: 'TV' })).toBeInTheDocument();
  expect(titles()).toEqual(['Severance', 'Bluey', 'andor']);
});

test('filters by status', async () => {
  fakeApi({ [tvRoute]: shows });
  showLibrary();
  await screen.findByText('Severance');
  await userEvent.selectOptions(screen.getByLabelText('Status'), 'Planned');
  expect(titles()).toEqual(['Bluey']);
  await userEvent.selectOptions(screen.getByLabelText('Status'), 'All');
  expect(titles()).toHaveLength(3);
});

test('sorts by title without regard to case', async () => {
  fakeApi({ [tvRoute]: shows });
  showLibrary();
  await screen.findByText('Severance');
  await userEvent.selectOptions(screen.getByLabelText('Sort by'), 'Title');
  expect(titles()).toEqual(['andor', 'Bluey', 'Severance']);
});

test('shows "No items to show." for an empty list', async () => {
  const answer = deferred<LibraryEntry[]>();
  fakeApi({ [tvRoute]: () => answer.promise });
  showLibrary();
  expect(screen.queryByText('No items to show.')).not.toBeInTheDocument();
  answer.resolve([]);
  expect(await screen.findByText('No items to show.')).toBeInTheDocument();
});

test('shows the API error', async () => {
  fakeApi({ [tvRoute]: problem(500, 'Broken.') });
  showLibrary();
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(screen.queryByText('No items to show.')).not.toBeInTheDocument();
});

test('ignores a late answer for the previous type', async () => {
  const movies = deferred<LibraryEntry[]>();
  fakeApi({ [movieRoute]: () => movies.promise, [tvRoute]: shows });
  const { rerender } = showLibrary('movies');
  await userEvent.selectOptions(screen.getByLabelText('Sort by'), 'Title');
  await rerender({ params: { type: 'tv' } });
  await screen.findByText('Severance');
  movies.resolve([entry({ item: { title: 'Heat', type: 'Movie' } })]);
  await new Promise((done) => setTimeout(done));
  await tick();
  expect(titles()).toEqual(['andor', 'Bluey', 'Severance']);
  expect(screen.getByLabelText('Sort by')).toHaveDisplayValue('Title');
});

test('an unknown type is not found', () => {
  const visitType = (type: string) => load({ params: { type } } as never);
  expect(() => visitType('nope')).toThrow(expect.objectContaining({ status: 404 }));
  expect(() => visitType('tv')).not.toThrow();
});
