<script lang="ts">
  import Icon from './Icon.svelte';

  let { onabout, onlogout }: { onabout: () => void; onlogout: () => void } = $props();

  let menu: HTMLDetailsElement;
  let summary: HTMLElement;

  function close() {
    menu.open = false;
    summary.focus();
  }

  function choose(action: () => void) {
    close();
    action();
  }
</script>

<svelte:window
  onclick={(event) => {
    if (!menu.contains(event.target as Node)) menu.open = false;
  }}
/>

<!-- svelte-ignore a11y_no_noninteractive_element_interactions -->
<details bind:this={menu} onkeydown={(event) => event.key === 'Escape' && menu.open && close()}>
  <summary bind:this={summary}><Icon name="user" /> Account</summary>
  <div class="menu">
    <button type="button" class="plain" onclick={() => choose(onabout)}>About MediaTrack</button>
    <button type="button" class="destructive" onclick={() => choose(onlogout)}>Log out</button>
  </div>
</details>

<style>
  details {
    position: relative;
  }

  summary {
    display: flex;
    align-items: center;
    gap: 12px;
    min-height: var(--hit-target);
    padding: 0 12px;
    border-radius: var(--radius-pill);
    color: var(--accent-text);
    cursor: pointer;
    list-style: none;
  }

  summary::-webkit-details-marker {
    display: none;
  }

  summary:hover {
    background: var(--fill);
  }

  .menu {
    position: absolute;
    z-index: 2;
    bottom: calc(100% + 4px);
    left: 0;
    display: grid;
    width: max-content;
    padding: 4px;
    border: 1px solid var(--separator);
    border-radius: var(--radius-sheet);
    background: var(--background);
    box-shadow: 0 8px 24px #00000038;
  }

  .menu button {
    justify-content: start;
  }

  @media (width < 700px) {
    .menu {
      top: calc(100% + 4px);
      right: 0;
      bottom: auto;
      left: auto;
    }
  }
</style>
