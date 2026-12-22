import { render, screen } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { createRawSnippet } from 'svelte';
import { beforeEach, expect, test, vi } from 'vitest';
import Sheet from './Sheet.svelte';

const children = createRawSnippet(() => ({ render: () => '<p>Content</p>' }));
const onclose = vi.fn();
const props = { open: true, title: 'Log entry', onclose, children };

beforeEach(() => onclose.mockClear());

test('opens as a dialog named by its title', async () => {
  const { rerender } = render(Sheet, { props: { ...props, open: false } });
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
  await rerender({ open: true });
  expect(screen.getByRole('dialog', { name: 'Log entry' })).toHaveTextContent('Content');
});

test('Cancel closes once', async () => {
  const { rerender } = render(Sheet, { props });
  await userEvent.click(screen.getByRole('button', { name: 'Cancel' }));
  await rerender({ open: false });
  expect(onclose).toHaveBeenCalledOnce();
});

// jsdom has no Escape handling for dialogs: the browser answers Escape by closing the dialog.
test('Escape closes once', async () => {
  const { rerender } = render(Sheet, { props });
  screen.getByRole<HTMLDialogElement>('dialog').close();
  await rerender({ open: false });
  expect(onclose).toHaveBeenCalledOnce();
});

test('closing from the page does not report a second close', async () => {
  const { rerender, unmount } = render(Sheet, { props });
  await rerender({ open: false });
  await rerender({ open: true });
  unmount();
  expect(onclose).not.toHaveBeenCalled();
});

test('focus returns to the control that opened it', () => {
  const opener = document.body.appendChild(document.createElement('button'));
  opener.focus();
  const { unmount } = render(Sheet, { props });
  screen.getByRole('button', { name: 'Cancel' }).focus();
  unmount();
  expect(opener).toHaveFocus();
  opener.remove();
});

test('a busy sheet stays open', async () => {
  render(Sheet, { props: { ...props, busy: true } });
  expect(screen.getByRole('button', { name: 'Cancel' })).toBeDisabled();
  const escape = new Event('cancel', { cancelable: true });
  screen.getByRole('dialog').dispatchEvent(escape);
  expect(escape.defaultPrevented).toBe(true);
});
