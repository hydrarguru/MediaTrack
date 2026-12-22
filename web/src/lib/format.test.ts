import { expect, test } from 'vitest';
import { catalogItem, entry, logEntry } from '../test/samples.ts';
import {
  entryMeta,
  logDates,
  logScores,
  longDate,
  progressText,
  recentMeta,
  shortDate,
  stars,
  today,
} from './format.ts';

test('today is the local date, not UTC', () => {
  expect(today(new Date(2026, 0, 5, 0, 30))).toBe('2026-01-05');
  expect(today(new Date(2026, 0, 5, 23, 30))).toBe('2026-01-05');
});

test('dates read the same in every time zone', () => {
  expect(longDate('2026-09-01')).toBe('1 Sep 2026');
  expect(shortDate('2026-09-01')).toBe('Sep 1');
});

test('half stars read as stars', () => {
  expect(stars(7)).toBe('3.5');
  expect(stars(8)).toBe('4');
});

test.each([
  ['2026-09-01', '2026-09-03', '1 Sep 2026 – 3 Sep 2026'],
  [null, '2026-09-03', 'Finished 3 Sep 2026'],
  ['2026-09-01', null, 'Started 1 Sep 2026'],
  [null, null, 'No dates'],
])('a log from %s to %s reads "%s"', (startedOn, finishedOn, expected) => {
  expect(logDates(logEntry({ startedOn, finishedOn }))).toBe(expected);
});

test('scores follow the criteria order and skip missing ones', () => {
  expect(logScores(logEntry({ scores: { acting: 7, story: 8 } }), 'Movie')).toBe(
    'Story 4 · Acting 3.5',
  );
});

test('an entry shows its year when it has one', () => {
  expect(entryMeta(entry({ item: { year: 2023 } }))).toBe('2023 · In progress');
  expect(entryMeta(entry({ item: { year: null } }))).toBe('In progress');
});

test('TV progress counts episodes', () => {
  const progress = { entryId: 'entry-1', watchedCount: 1, lastSeason: 1, lastEpisode: 1 };
  expect(progressText(entry(), progress)).toBe('1 episode watched · last S1E1');
  expect(
    progressText(entry(), { ...progress, watchedCount: 12, lastSeason: 2, lastEpisode: 3 }),
  ).toBe('12 episodes watched · last S2E3');
  expect(progressText(entry())).toBe('No episodes watched yet');
});

test('other progress is the local day of the last update', () => {
  const updatedAt = new Date(2026, 8, 1, 0, 30).toISOString();
  expect(progressText(entry({ updatedAt, item: { type: 'Movie' } }))).toBe('Updated Sep 1');
});

test('a recent log leaves out missing parts', () => {
  const movie = entry({ item: catalogItem({ type: 'Movie' }) });
  expect(
    recentMeta({ entry: movie, log: logEntry({ overallStars: 4, finishedOn: '2026-09-03' }) }),
  ).toBe('Movie · ★ 4.0 · Sep 3');
  expect(recentMeta({ entry: movie, log: logEntry() })).toBe('Movie');
});
