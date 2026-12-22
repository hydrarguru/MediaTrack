import { expect, test } from 'vitest';
import { criteria } from './criteria.ts';

test('every type has five criteria with unique keys', () => {
  for (const list of Object.values(criteria)) {
    expect(new Set(list.map((criterion) => criterion.key)).size).toBe(5);
  }
  expect(Object.keys(criteria)).toEqual(['Movie', 'TvShow', 'Book', 'Game']);
});
