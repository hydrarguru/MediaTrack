<script lang="ts">
  import { goto } from '$app/navigation';
  import { page } from '$app/state';
  import { api, errorMessage } from '#lib/api.ts';
  import ErrorBanner from '#lib/components/ErrorBanner.svelte';
  import { safeNext } from '#lib/session.ts';

  let email = $state('');
  let password = $state('');
  let error = $state<string | null>(null);
  let busy = $state(false);
  let form: HTMLFormElement;

  async function logIn(createAccount: boolean) {
    if (busy) return;
    busy = true;
    error = null;
    try {
      if (createAccount) await api.register(email, password);
      await api.login(email, password);
      await goto(safeNext(page.url.searchParams.get('next')), { replace: true });
    } catch (e) {
      error = errorMessage(e);
    } finally {
      busy = false;
    }
  }
</script>

<svelte:head>
  <title>Log in · MediaTrack</title>
</svelte:head>

<main>
  <h1 class="large-title">MediaTrack</h1>
  <form
    bind:this={form}
    onsubmit={(event) => {
      event.preventDefault();
      void logIn(false);
    }}
  >
    <label class="field">
      <span class="caption">Email</span>
      <input
        type="email"
        autocomplete="username"
        placeholder="you@example.com"
        required
        bind:value={email}
      />
    </label>
    <label class="field">
      <span class="caption">Password</span>
      <input type="password" autocomplete="current-password" required bind:value={password} />
    </label>
    <ErrorBanner message={error} />
    <button type="submit" class="filled">Log in</button>
    <button
      type="button"
      class="plain"
      onclick={() => {
        if (form.reportValidity()) void logIn(true);
      }}
    >
      Create account
    </button>
  </form>
</main>

<style>
  main {
    display: grid;
    align-content: center;
    gap: 24px;
    max-width: 460px;
    min-height: 100dvh;
    margin: 0 auto;
    padding: 48px 20px;
  }

  form {
    display: grid;
    gap: 16px;
  }
</style>
