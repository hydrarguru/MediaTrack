import { render, screen } from '@testing-library/svelte';
import { expect, test, vi } from 'vitest';
import { page } from '../test/mocks.svelte.ts';
import ErrorPage from './+error.svelte';

vi.mock('$app/state', () => import('../test/mocks.svelte.ts'));

test.each([
  [404, 'Page not found'],
  [500, 'Something went wrong'],
])('a %s shows "%s" with a way home', (status, heading) => {
  page.status = status;
  render(ErrorPage);
  expect(screen.getByRole('heading', { name: heading })).toBeInTheDocument();
  expect(screen.getByRole('link', { name: 'Go to Home' })).toHaveAttribute('href', '/');
});
