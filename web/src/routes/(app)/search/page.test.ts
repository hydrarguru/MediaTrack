import { render, screen } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { tick } from 'svelte';
import { expect, test, vi } from 'vitest';
import type { AddToLibrary, CatalogItem } from '#lib/types.ts';
import { catalogItem, deferred, entry, fakeApi, problem } from '../../../test/fakeApi.ts';
import Search from './+page.svelte';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const movie = catalogItem({ type: 'Movie', title: 'Heat', year: 1995, externalId: '949' });
const heatRoute = 'GET /api/catalog/movies?query=heat';
const addRoute = 'POST /api/library';

const settle = async () => {
  await new Promise((done) => setTimeout(done));
  await tick();
};

async function search(query: string) {
  const field = screen.getByLabelText('Search by title');
  await userEvent.clear(field);
  await userEvent.type(field, `${query}{Enter}`);
}

test('searches the chosen type with a trimmed query', async () => {
  const { calls } = fakeApi({ 'GET /api/catalog/tv?query=severance': [catalogItem()] });
  render(Search);
  await userEvent.click(screen.getByRole('radio', { name: 'TV' }));
  await search('  severance ');
  expect(await screen.findByText('Severance (2022)')).toBeInTheDocument();
  expect(calls).toHaveLength(1);
});

test('a blank query sends nothing', async () => {
  const { calls } = fakeApi({});
  render(Search);
  await search('   ');
  expect(calls).toEqual([]);
});

test('ignores results from an outdated search', async () => {
  const first = deferred<CatalogItem[]>();
  fakeApi({
    'GET /api/catalog/movies?query=alien': () => first.promise,
    [heatRoute]: [movie],
  });
  render(Search);
  await search('alien');
  expect(screen.getByRole('status')).toHaveTextContent('Searching…');
  await search('heat');
  await screen.findByText('Heat (1995)');
  first.resolve([catalogItem({ title: 'Alien' })]);
  await settle();
  expect(screen.getByText('Heat (1995)')).toBeInTheDocument();
  expect(screen.queryByText(/Alien/)).not.toBeInTheDocument();
});

test.each([
  ['the type changes', () => userEvent.click(screen.getByRole('radio', { name: 'Books' }))],
  ['the query is emptied', () => userEvent.clear(screen.getByLabelText('Search by title'))],
])('clears results when %s', async (_, change) => {
  const late = deferred<CatalogItem[]>();
  let answer: unknown = [movie];
  fakeApi({ [heatRoute]: () => answer });
  render(Search);
  await search('heat');
  await screen.findByText('Heat (1995)');
  await change();
  expect(screen.queryByText('Heat (1995)')).not.toBeInTheDocument();

  answer = late.promise;
  await userEvent.click(screen.getByRole('radio', { name: 'Movies' }));
  await search('heat');
  await change();
  expect(screen.getByRole('status').textContent).toBe('');
  late.resolve([movie]);
  await settle();
  expect(screen.queryByText('Heat (1995)')).not.toBeInTheDocument();
});

test('adds with the chosen status', async () => {
  const { calls } = fakeApi({ [heatRoute]: [movie], [addRoute]: entry() });
  render(Search);
  await userEvent.selectOptions(screen.getByLabelText('Add as'), 'Completed');
  await search('heat');
  await userEvent.click(await screen.findByRole('button', { name: 'Add Heat' }));
  expect(await screen.findByText('Added')).toHaveFocus();
  expect(screen.queryByRole('button', { name: 'Add Heat' })).not.toBeInTheDocument();
  expect(screen.getByRole('status')).toHaveTextContent('Added Heat');
  expect(calls[1].body).toEqual({
    id: expect.stringMatching(/^.{14}7/),
    source: 'Tmdb',
    externalId: '949',
    type: 'Movie',
    status: 'Completed',
  });
});

test('a second click while adding sends nothing', async () => {
  const answer = deferred<unknown>();
  const { calls } = fakeApi({ [heatRoute]: [movie], [addRoute]: () => answer.promise });
  render(Search);
  await search('heat');
  await userEvent.dblClick(await screen.findByRole('button', { name: 'Add Heat' }));
  expect(calls.filter(({ route }) => route === addRoute)).toHaveLength(1);
  answer.resolve(entry());
  await screen.findByText('Added');
});

test('retries with the same id', async () => {
  const { calls } = fakeApi({ [heatRoute]: [movie], [addRoute]: problem(502, 'Try later.') });
  render(Search);
  await search('heat');
  const add = async () => {
    await userEvent.click(await screen.findByRole('button', { name: 'Add Heat' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Try later.');
  };
  await add();
  await add();
  await userEvent.selectOptions(screen.getByLabelText('Add as'), 'Dropped');
  await add();
  const [first, second, third] = calls.slice(1).map(({ body }) => (body as AddToLibrary).id);
  expect(second).toBe(first);
  expect(third).not.toBe(first);
});

test('shows author and Google Books link for books', async () => {
  fakeApi({
    'GET /api/catalog/books?query=left%20hand': [
      catalogItem({
        source: 'GoogleBooks',
        type: 'Book',
        externalId: 'a&b',
        title: 'The Left Hand of Darkness',
        creator: 'Ursula K. Le Guin',
      }),
    ],
  });
  render(Search);
  await userEvent.click(screen.getByRole('radio', { name: 'Books' }));
  await search('left hand');
  expect(await screen.findByText('by Ursula K. Le Guin')).toBeInTheDocument();
  const link = screen.getByRole('link', { name: 'View on Google Books' });
  expect(link).toHaveAttribute('href', 'https://books.google.com/books?id=a%26b');
  expect(link).toHaveAttribute('rel', 'noopener noreferrer');
});

test('says when nothing matches', async () => {
  fakeApi({ [heatRoute]: [] });
  render(Search);
  await search('heat');
  expect(await screen.findByText('No results. Try another title.')).toBeInTheDocument();
});

test('shows the API error', async () => {
  fakeApi({ [heatRoute]: problem(502, 'The catalog is unavailable. Try again later.') });
  render(Search);
  await search('heat');
  expect(await screen.findByRole('alert')).toHaveTextContent('The catalog is unavailable.');
  expect(screen.getByRole('status').textContent).toBe('');
});
