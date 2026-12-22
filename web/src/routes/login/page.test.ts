import { render, screen } from '@testing-library/svelte';
import userEvent from '@testing-library/user-event';
import { beforeEach, expect, test, vi } from 'vitest';
import { goto } from '$app/navigation';
import { deferred, fakeApi, problem } from '../../test/fakeApi.ts';
import { visit } from '../../test/mocks.svelte.ts';
import Login from './+page.svelte';

vi.mock('$app/navigation', () => ({ goto: vi.fn() }));
vi.mock('$app/state', () => import('../../test/mocks.svelte.ts'));

const loginRoute = 'POST /api/auth/login?useCookies=true';
const registerRoute = 'POST /api/auth/register';

beforeEach(() => {
  vi.mocked(goto).mockClear();
  visit('/login');
});

async function fillIn() {
  const user = userEvent.setup();
  render(Login);
  await user.type(screen.getByLabelText('Email'), 'reader@example.com');
  await user.type(screen.getByLabelText('Password'), 'made-up');
  return user;
}

test('logs in and returns to the page you came from', async () => {
  visit('/login?next=/library/tv');
  const { calls } = fakeApi({ [loginRoute]: new Response(null) });
  const user = await fillIn();
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  expect(calls).toEqual([
    { route: loginRoute, body: { email: 'reader@example.com', password: 'made-up' } },
  ]);
  expect(goto).toHaveBeenCalledExactlyOnceWith('/library/tv', { replace: true });
});

test('creates the account, then logs in', async () => {
  const { calls } = fakeApi({
    [registerRoute]: new Response(null),
    [loginRoute]: new Response(null),
  });
  const user = await fillIn();
  await user.click(screen.getByRole('button', { name: 'Create account' }));
  expect(calls.map(({ route }) => route)).toEqual([registerRoute, loginRoute]);
  expect(goto).toHaveBeenCalledExactlyOnceWith('/', { replace: true });
});

test('creating an account needs both fields', async () => {
  const { calls } = fakeApi({});
  render(Login);
  await userEvent.click(screen.getByRole('button', { name: 'Create account' }));
  expect(calls).toEqual([]);
});

test('shows the API message and keeps the email', async () => {
  fakeApi({ [loginRoute]: problem(401, 'Unauthorized') });
  const user = await fillIn();
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  expect(await screen.findByRole('alert')).toHaveTextContent(
    'Wrong email or password, or your session has expired.',
  );
  expect(screen.getByLabelText('Email')).toHaveValue('reader@example.com');
  expect(goto).not.toHaveBeenCalled();
});

test('ignores a second click while logging in', async () => {
  const answer = deferred<Response>();
  const { calls } = fakeApi({ [loginRoute]: () => answer.promise });
  const user = await fillIn();
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  await user.click(screen.getByRole('button', { name: 'Log in' }));
  await user.type(screen.getByLabelText('Password'), '{Enter}');
  expect(calls).toHaveLength(1);
  answer.resolve(new Response(null));
  await vi.waitFor(() => expect(goto).toHaveBeenCalledOnce());
});
