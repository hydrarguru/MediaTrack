<script lang="ts">
  import { goto } from '$app/navigation';
  import { resolve } from '$app/paths';
  import { page } from '$app/state';
  import { api, errorMessage } from '#lib/api.ts';
  import AboutDialog from '#lib/components/AboutDialog.svelte';
  import AccountMenu from '#lib/components/AccountMenu.svelte';
  import ConnectionStatus from '#lib/components/ConnectionStatus.svelte';
  import ErrorBanner from '#lib/components/ErrorBanner.svelte';
  import Icon, { type IconName } from '#lib/components/Icon.svelte';
  import { mediaTypes } from '#lib/media.ts';
  import type { LayoutProps } from './$types';

  type Link = { name: string; icon: IconName; href: string; section?: string };

  let { children }: LayoutProps = $props();

  let showsAbout = $state(false);
  let error = $state<string | null>(null);

  const home: Link = { name: 'Home', icon: 'home', href: resolve('/(app)') };
  const search: Link = { name: 'Search', icon: 'search', href: resolve('/(app)/search') };
  const libraries: Link[] = mediaTypes.map(({ slug, name, icon }) => ({
    name,
    icon,
    href: resolve('/(app)/library/[type]', { type: slug }),
  }));
  const library: Link = {
    name: 'Library',
    icon: 'library',
    href: libraries[0].href,
    section: '/library',
  };

  function current({ href, section = href }: Link) {
    const path = page.url.pathname;
    return path === section || (href !== home.href && path.startsWith(`${section}/`))
      ? 'page'
      : undefined;
  }

  async function logOut() {
    error = null;
    try {
      await api.logout();
      await goto(resolve('/login'));
    } catch (e) {
      error = errorMessage(e);
    }
  }
</script>

{#snippet link(item: Link)}
  <a href={item.href} aria-current={current(item)}><Icon name={item.icon} />{item.name}</a>
{/snippet}

<a class="skip" href="#content">Skip to content</a>

<div class="shell">
  <header>
    <p class="title2">MediaTrack</p>
    <nav class="main" aria-label="Main">
      {@render link(home)}
      {@render link(search)}
      <hr />
      {#each libraries as item (item.href)}{@render link(item)}{/each}
    </nav>
    <div class="account">
      <ConnectionStatus />
      <AccountMenu onabout={() => (showsAbout = true)} onlogout={logOut} />
    </div>
  </header>

  <main id="content" tabindex="-1">
    {#if error}
      <div class="error"><ErrorBanner message={error} /></div>
    {/if}
    {@render children()}
  </main>

  <nav class="tabs" aria-label="Tabs">
    {#each [home, library, search] as item (item.name)}{@render link(item)}{/each}
  </nav>
</div>

<AboutDialog open={showsAbout} onclose={() => (showsAbout = false)} />

<style>
  .skip {
    position: absolute;
    z-index: 3;
    top: 8px;
    left: 8px;
    padding: 12px 16px;
    border-radius: var(--radius-pill);
    background: var(--background);
  }

  .skip:not(:focus) {
    clip-path: inset(50%);
  }

  .shell {
    display: grid;
    grid-template-columns: 240px minmax(0, 1fr);
    min-height: 100dvh;
  }

  header {
    position: sticky;
    top: 0;
    display: flex;
    flex-direction: column;
    gap: 8px;
    height: 100dvh;
    padding: 20px 8px 8px;
    background: var(--cell);
  }

  header .title2 {
    padding: 0 8px;
  }

  nav a {
    display: flex;
    align-items: center;
    min-height: var(--hit-target);
    border-radius: var(--radius-pill);
    text-decoration: none;
  }

  .main {
    display: grid;
    flex: 1;
    align-content: start;
    gap: 4px;
    /* Room for the focus ring, which scrolling would clip. */
    margin: -4px;
    padding: 4px;
    overflow-y: auto;
  }

  .main a {
    gap: 12px;
    padding: 0 12px;
    color: var(--label);
  }

  .main a:hover,
  .main a[aria-current] {
    background: var(--fill);
  }

  .main a[aria-current] {
    color: var(--accent-text);
  }

  hr {
    width: calc(100% - 16px);
    margin: 4px auto;
    border: 0;
    border-top: 1px solid var(--separator);
  }

  .account {
    display: grid;
    gap: 4px;
  }

  .account > :global([role='status']) {
    padding: 0 12px;
  }

  main {
    min-width: 0;
    padding-bottom: var(--tab-bar-clearance);
  }

  main:focus {
    outline: none;
  }

  .error {
    padding: var(--page-margin) var(--page-margin) 0;
  }

  .tabs {
    display: none;
  }

  @media (width < 700px) {
    .shell {
      grid-template-columns: minmax(0, 1fr);
      grid-template-rows: auto 1fr;
    }

    header {
      position: static;
      height: auto;
      padding: env(safe-area-inset-top) 4px 0;
    }

    header .title2,
    .main {
      display: none;
    }

    .account {
      display: flex;
      align-items: center;
      justify-content: space-between;
    }

    .tabs {
      position: fixed;
      z-index: 1;
      bottom: calc(16px + env(safe-area-inset-bottom));
      left: 50%;
      display: flex;
      gap: 2px;
      padding: 5px;
      border: 1px solid var(--tab-bar-edge);
      border-radius: var(--radius-pill);
      background: var(--tab-bar);
      box-shadow: 0 8px 24px #00000038;
      translate: -50%;
    }

    .tabs a {
      flex-direction: column;
      justify-content: center;
      gap: 2px;
      min-width: 70px;
      padding: 2px 12px;
      color: var(--secondary-label);
      font-size: 0.75rem;
      line-height: 1.33;
    }

    .tabs a[aria-current] {
      background: var(--tab-bar-selected);
      color: var(--accent-text);
    }
  }
</style>
