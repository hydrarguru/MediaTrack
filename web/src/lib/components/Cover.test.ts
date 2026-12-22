import { fireEvent, render } from '@testing-library/svelte';
import { expect, test } from 'vitest';
import Cover from './Cover.svelte';

const url = 'https://image.example/cover.jpg';

test('a cover is decorative and loads when needed', () => {
  const { container } = render(Cover, { props: { url } });
  const image = container.querySelector('img')!;
  expect(image).toHaveAttribute('src', url);
  expect(image).toHaveAttribute('alt', '');
  expect(image).toHaveAttribute('loading', 'lazy');
});

test('a missing cover leaves the placeholder', () => {
  const { container } = render(Cover, { props: { url: null } });
  expect(container.querySelector('.cover')).toBeInTheDocument();
  expect(container.querySelector('img')).not.toBeInTheDocument();
});

test('an image error leaves the placeholder until the address changes', async () => {
  const { container, rerender } = render(Cover, { props: { url } });
  await fireEvent.error(container.querySelector('img')!);
  expect(container.querySelector('.cover')).toBeInTheDocument();
  expect(container.querySelector('img')).not.toBeInTheDocument();
  await rerender({ url: 'https://image.example/other.jpg' });
  expect(container.querySelector('img')).toBeInTheDocument();
});
