import { fireEvent, render, screen, waitFor, within } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { beforeEach, expect, test, vi } from 'vitest';
import { goto } from '$app/navigation';
import type { AddToLibrary, LogEntry, SaveLog } from '#lib/types.ts';
import { deferred, entry, fakeApi, json, logEntry, problem } from '../../../../../test/fakeApi.ts';
import ItemPage from './+page.svelte';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));

const movie = entry({
  item: { type: 'Movie', title: 'Heat', year: 1995, creator: 'Michael Mann' },
});
const libraryRoute = 'GET /api/library?type=Movie';
const logsRoute = 'GET /api/library/entry-1/logs';
const statusRoute = 'POST /api/library';

const base = (logs: LogEntry[] = []) => ({ [libraryRoute]: [movie], [logsRoute]: logs });

/** Accepts every save, so tests don't need to know the new id in advance. */
function fakeApiWithSaves(save: () => unknown, logs: LogEntry[] = []) {
  const { calls } = fakeApi(base(logs));
  const saves: { id: string; log: SaveLog }[] = [];
  const answer = globalThis.fetch;
  vi.stubGlobal('fetch', async (url: string, init: RequestInit) => {
    if (init.method !== 'PUT') return answer(url, init);
    saves.push({
      id: url.replace('/api/library/entry-1/logs/', ''),
      log: JSON.parse(init.body as string),
    });
    const result = await save();
    return result instanceof Response ? result : json({});
  });
  return { calls, saves };
}

function showItem(id = 'entry-1', type = 'movies') {
  return render(ItemPage, { props: { params: { type, id } } as never });
}

async function openEditor() {
  await userEvent.click(await screen.findByRole('button', { name: 'Add log' }));
  return within(screen.getByRole('dialog', { name: 'Log entry' }));
}

const save = () => userEvent.click(screen.getByRole('button', { name: /^Sav/ }));
const choose = (status: string) => userEvent.selectOptions(screen.getByLabelText('Status'), status);

beforeEach(() => {
  sessionStorage.clear();
  vi.mocked(goto).mockClear();
});

test('shows the item', async () => {
  fakeApi(base());
  showItem();
  expect(await screen.findByRole('heading', { level: 1, name: 'Heat' })).toBeInTheDocument();
  expect(screen.getByText('Movie · 1995')).toBeInTheDocument();
  expect(screen.getByText('Michael Mann')).toBeInTheDocument();
  expect(screen.getByLabelText('Status')).toHaveDisplayValue('In progress');
});

test('shows "Item not found" with a link to the library', async () => {
  fakeApi({ [libraryRoute]: [movie] });
  showItem('nope');
  expect(await screen.findByRole('heading', { name: 'Item not found' })).toBeInTheDocument();
  expect(screen.getByRole('link', { name: 'Go to Movies' })).toHaveAttribute(
    'href',
    '/library/movies',
  );
});

test('a failed library call is an error, not a missing item', async () => {
  fakeApi({ [libraryRoute]: problem(500, 'Broken.') });
  showItem();
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(screen.queryByText('Item not found')).not.toBeInTheDocument();
});

test('going to another item replaces the first', async () => {
  const other = entry({ id: 'entry-2', status: 'Dropped', item: { type: 'Movie', title: 'Ran' } });
  fakeApi({ ...base(), [libraryRoute]: [movie, other], 'GET /api/library/entry-2/logs': [] });
  const { rerender } = showItem();
  await screen.findByRole('heading', { name: 'Heat' });
  await rerender({ params: { type: 'movies', id: 'entry-2' } });
  expect(await screen.findByRole('heading', { name: 'Ran' })).toBeInTheDocument();
  expect(screen.getByLabelText('Status')).toHaveDisplayValue('Dropped');
});

test('saves a new status at once', async () => {
  const { calls } = fakeApi({ ...base(), [statusRoute]: movie });
  showItem();
  await screen.findByText('Heat');
  await choose('Completed');
  expect(calls.find(({ route }) => route === statusRoute)?.body).toEqual({
    id: expect.stringMatching(/^.{14}7/),
    source: 'Tmdb',
    externalId: '95396',
    type: 'Movie',
    status: 'Completed',
  });
});

test('puts the status back when saving fails', async () => {
  fakeApi({ ...base(), [statusRoute]: problem(500, 'Broken.') });
  showItem();
  await screen.findByText('Heat');
  await choose('Completed');
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(screen.getByLabelText('Status')).toHaveDisplayValue('In progress');
});

test('saves quick status changes in order', async () => {
  const first = deferred<unknown>();
  const sent: string[] = [];
  fakeApi({
    ...base(),
    [statusRoute]: (body: unknown) => {
      sent.push((body as AddToLibrary).status);
      return sent.length === 1 ? first.promise : problem(500, 'Broken.');
    },
  });
  showItem();
  await screen.findByText('Heat');
  await choose('Completed');
  await choose('Dropped');
  expect(sent).toEqual(['Completed']);
  first.resolve(movie);
  await screen.findByRole('alert');
  expect(sent).toEqual(['Completed', 'Dropped']);
  expect(screen.getByLabelText('Status')).toHaveDisplayValue('Completed');
});

test('lists logs', async () => {
  const log = logEntry({
    finishedOn: '2026-09-03',
    scores: { story: 8, acting: 7 },
    overallStars: 3.8,
    review: 'A **great** film',
  });
  fakeApi(base([log]));
  showItem();
  const row = (await screen.findByText('Finished 3 Sep 2026')).closest('li')!;
  expect(row).toHaveTextContent('★ 3.8');
  expect(row).toHaveTextContent('Story 4 · Acting 3.5');
  expect(within(row).getByText('great').tagName).toBe('STRONG');
  expect(screen.queryByText(/No logs yet/)).not.toBeInTheDocument();
});

test('says when there are no logs', async () => {
  fakeApi(base());
  showItem();
  expect(
    await screen.findByText('No logs yet. Add one when you start or finish.'),
  ).toBeInTheDocument();
});

test('a failed logs call is an error, not an empty list', async () => {
  fakeApi({ ...base(), [logsRoute]: problem(500, 'Broken.') });
  showItem();
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(screen.queryByText(/No logs yet/)).not.toBeInTheDocument();
});

test('hides a spoiler review until asked', async () => {
  fakeApi(base([logEntry({ review: 'The butler did it', containsSpoilers: true })]));
  const { container } = showItem();
  const show = await screen.findByRole('button', { name: 'Show review (contains spoilers)' });
  expect(container.innerHTML).not.toContain('The butler did it');
  await userEvent.click(show);
  expect(screen.getByText('The butler did it')).toBeInTheDocument();
  expect(show).not.toBeInTheDocument();
});

test('asks before deleting a log', async () => {
  let logs = [logEntry({ finishedOn: '2026-09-03' })];
  const deleteRoute = 'DELETE /api/library/entry-1/logs/log-1';
  const { calls } = fakeApi({
    ...base(),
    [logsRoute]: () => logs,
    [deleteRoute]: () => {
      logs = [];
    },
  });
  const deletes = () => calls.filter(({ route }) => route === deleteRoute).length;
  showItem();
  const ask = async () => {
    await userEvent.click(
      await screen.findByRole('button', { name: 'Delete log: Finished 3 Sep 2026' }),
    );
    return within(screen.getByRole('dialog', { name: 'Delete this log?' }));
  };

  const dialog = await ask();
  expect(dialog.getByText('Its scores and review are deleted too.')).toBeInTheDocument();
  await userEvent.click(dialog.getByRole('button', { name: 'Cancel' }));
  expect(deletes()).toBe(0);

  await userEvent.click((await ask()).getByRole('button', { name: 'Delete' }));
  await waitFor(() => expect(screen.queryByText('Finished 3 Sep 2026')).not.toBeInTheDocument());
  expect(deletes()).toBe(1);
  expect(screen.getByRole('heading', { name: 'Logs' })).toHaveFocus();
});

test('a failed delete keeps the log', async () => {
  fakeApi({
    ...base([logEntry()]),
    'DELETE /api/library/entry-1/logs/log-1': problem(500, 'Broken.'),
  });
  showItem();
  await userEvent.click(await screen.findByRole('button', { name: 'Delete log: No dates' }));
  await userEvent.click(screen.getByRole('button', { name: 'Delete' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('Broken.');
  expect(screen.getByText('No dates')).toBeInTheDocument();
});

test('sends scores as half stars and leaves out empty ones', async () => {
  const { saves } = fakeApiWithSaves(() => ({}));
  showItem();
  const editor = await openEditor();
  const story = within(editor.getByRole('group', { name: 'Story' }));
  await userEvent.click(story.getByRole('radio', { name: '3.5 stars' }));
  await userEvent.click(
    within(editor.getByRole('group', { name: 'Acting' })).getByRole('radio', { name: '1 star' }),
  );
  await userEvent.click(editor.getByRole('button', { name: 'Clear Acting score' }));
  await save();
  expect(saves[0].log.scores).toEqual({ story: 7 });
});

test('sends empty dates and a blank review as null', async () => {
  const { saves } = fakeApiWithSaves(() => ({}));
  showItem();
  const editor = await openEditor();
  await userEvent.type(editor.getByLabelText('Review'), '  ');
  await save();
  expect(saves[0].log).toEqual({
    startedOn: null,
    finishedOn: null,
    scores: {},
    review: null,
    containsSpoilers: false,
  });
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
});

test('a saved log appears in the list', async () => {
  const logs: LogEntry[] = [];
  fakeApiWithSaves(() => logs.push(logEntry({ finishedOn: '2026-09-03' })), logs);
  showItem();
  await openEditor();
  await save();
  expect(await screen.findByText('Finished 3 Sep 2026')).toBeInTheDocument();
});

test('opens an existing log with its values and saves to the same id', async () => {
  const values: SaveLog = {
    startedOn: '2026-09-01',
    finishedOn: '2026-09-03',
    scores: { story: 7 },
    review: 'Good',
    containsSpoilers: true,
  };
  const { saves } = fakeApiWithSaves(() => ({}), [logEntry(values)]);
  showItem();
  await userEvent.click(
    await screen.findByRole('button', { name: 'Edit log: 1 Sep 2026 – 3 Sep 2026' }),
  );
  await save();
  expect(saves).toEqual([{ id: 'log-1', log: values }]);
});

test('a retry reuses the id', async () => {
  const { saves } = fakeApiWithSaves(() => problem(500, 'Broken.'));
  showItem();
  await openEditor();
  await save();
  await screen.findByRole('alert');
  await save();
  await waitFor(() => expect(saves).toHaveLength(2));
  expect(saves[0].id).toMatch(/^.{14}7/);
  expect(saves[1].id).toBe(saves[0].id);
});

test('a second click while saving sends nothing', async () => {
  const answer = deferred<unknown>();
  const { saves } = fakeApiWithSaves(() => answer.promise);
  showItem();
  await openEditor();
  await save();
  await save();
  expect(screen.getByRole('button', { name: 'Cancel' })).toBeDisabled();
  expect(saves).toHaveLength(1);
  answer.resolve({});
  await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
});

test('keeps the editor open with the API message', async () => {
  const message = "The finish date can't be before the start date.";
  fakeApiWithSaves(() => json({ errors: { finishedOn: [message] } }, 400));
  showItem();
  const editor = await openEditor();
  await fireEvent.input(editor.getByLabelText('Started'), { target: { value: '2026-09-03' } });
  await save();
  expect(await editor.findByRole('alert')).toHaveTextContent(message);
  expect(editor.getByLabelText('Started')).toHaveValue('2026-09-03');
});

test('keeps the text when the session ends', async () => {
  let reply = new Response(null, { status: 401 });
  const { saves } = fakeApiWithSaves(() => reply);
  const { unmount } = showItem();
  const editor = await openEditor();
  await userEvent.type(editor.getByLabelText('Review'), 'A long review');
  await save();
  await waitFor(() => expect(goto).toHaveBeenCalledOnce());
  unmount();

  showItem();
  const reopened = within(await screen.findByRole('dialog', { name: 'Log entry' }));
  expect(reopened.getByLabelText('Review')).toHaveValue('A long review');
  reply = json({});
  await save();
  expect(saves[1]).toEqual(saves[0]);
});

test('other failures leave no draft behind', async () => {
  fakeApiWithSaves(() => problem(500, 'Broken.'));
  const { unmount } = showItem();
  await openEditor();
  await save();
  await screen.findByRole('alert');
  unmount();
  showItem();
  await screen.findByText('Heat');
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
});

test('shows seasons for a TV show', async () => {
  fakeApi({
    'GET /api/library?type=TvShow': [entry()],
    [logsRoute]: [],
    'GET /api/library/entry-1/seasons': [],
  });
  showItem('entry-1', 'tv');
  expect(await screen.findByRole('heading', { name: 'Seasons' })).toBeInTheDocument();
});

test("seasons aren't shown for a movie", async () => {
  fakeApi(base());
  showItem();
  await screen.findByText('Heat');
  expect(screen.queryByRole('heading', { name: 'Seasons' })).not.toBeInTheDocument();
});
