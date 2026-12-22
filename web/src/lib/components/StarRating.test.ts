import { render, screen, within } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { expect, test } from 'vitest';
import StarRating from './StarRating.svelte';

function showRating(initial: number | null) {
  const rating = { value: initial };
  render(StarRating, {
    props: {
      label: 'Story',
      get value() {
        return rating.value;
      },
      set value(next) {
        rating.value = next;
      },
    },
  });
  return rating;
}

test('is a group named by its criterion with ten half-star steps', () => {
  showRating(7);
  const options = within(screen.getByRole('group', { name: 'Story' })).getAllByRole('radio');
  expect(options).toHaveLength(10);
  expect(screen.getByRole('radio', { name: '3.5 stars' })).toBeChecked();
  expect(screen.getByRole('radio', { name: '1 star' })).not.toBeChecked();
});

test('choosing 3.5 stars gives 7', async () => {
  const rating = showRating(null);
  await userEvent.click(screen.getByRole('radio', { name: '3.5 stars' }));
  expect(rating.value).toBe(7);
});

test('arrow keys move by half a star', async () => {
  const rating = showRating(7);
  await userEvent.tab();
  expect(screen.getByRole('radio', { name: '3.5 stars' })).toHaveFocus();
  await userEvent.keyboard('{ArrowRight}');
  expect(rating.value).toBe(8);
  await userEvent.keyboard('{ArrowLeft}{ArrowLeft}');
  expect(rating.value).toBe(6);
});

test('Clear removes the score', async () => {
  const rating = showRating(7);
  await userEvent.click(screen.getByRole('button', { name: 'Clear Story score' }));
  expect(rating.value).toBeNull();
});
