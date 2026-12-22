import { expect, test } from 'vitest';
import { label, mediaTypes, slugForType, statuses, typeForSlug } from './media.ts';

test('every address converts to a type and back', () => {
  expect(mediaTypes.map(({ slug }) => slug)).toEqual(['movies', 'tv', 'books', 'games']);
  for (const { slug, type } of mediaTypes) {
    expect(typeForSlug(slug)).toBe(type);
    expect(slugForType(type)).toBe(slug);
  }
});

test('an unknown address has no type', () => expect(typeForSlug('nope')).toBeUndefined());

test('labels are in sentence case', () => {
  expect(label('TvShow')).toBe('Tv show');
  expect(statuses.map(label)).toEqual([
    'Planned',
    'In progress',
    'Completed',
    'On hold',
    'Dropped',
  ]);
});
