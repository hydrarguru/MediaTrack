import { expect, test } from 'vitest';
import { uuidv7 } from './uuid.ts';

test('ids are version 7 and sort by time', () => {
  expect(uuidv7()).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
  expect(uuidv7(1000) < uuidv7(2000)).toBe(true);
  expect(uuidv7(1000)).not.toBe(uuidv7(1000));
});

test('ids start with the time in milliseconds', () => {
  expect(uuidv7(0x0123456789ab)).toMatch(/^01234567-89ab-7/);
});
