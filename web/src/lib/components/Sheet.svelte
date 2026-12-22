<script lang="ts">
  import type { Snippet } from 'svelte';

  let {
    open,
    title,
    closeLabel = 'Cancel',
    busy = false,
    onclose,
    children,
    actions,
  }: {
    open: boolean;
    title: string;
    closeLabel?: string;
    busy?: boolean;
    onclose: () => void;
    children: Snippet;
    actions?: Snippet;
  } = $props();

  const titleId = $props.id();
  let element: HTMLDialogElement;

  $effect(() => {
    if (!open) return;
    const dialog = element;
    const opener = document.activeElement as HTMLElement | null;
    const closed = () => onclose();
    dialog.showModal();
    dialog.addEventListener('close', closed);
    return () => {
      dialog.removeEventListener('close', closed);
      dialog.close();
      // The browser restores focus only while the dialog is still in the page.
      opener?.focus();
    };
  });
</script>

<dialog
  bind:this={element}
  aria-labelledby={titleId}
  oncancel={(event) => busy && event.preventDefault()}
>
  {#if open}
    <h2 id={titleId} class="title3">{title}</h2>
    {@render children()}
    <div class="actions">
      <button type="button" class="plain" disabled={busy} onclick={() => element.close()}>
        {closeLabel}
      </button>
      {@render actions?.()}
    </div>
  {/if}
</dialog>

<style>
  dialog {
    width: calc(100% - 32px);
    max-width: 560px;
    max-height: calc(100dvh - 32px);
    padding: 20px;
    border: 0;
    border-radius: var(--radius-sheet);
    background: var(--grouped-background);
    color: var(--label);
    overflow: auto;
    overscroll-behavior: contain;
  }

  dialog[open] {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 14px;
  }

  dialog::backdrop {
    background: #00000066;
  }

  @media (width < 700px) {
    dialog {
      width: 100%;
      max-width: none;
      margin-bottom: 0;
      padding: 16px;
      border-end-start-radius: 0;
      border-end-end-radius: 0;
    }
  }

  :global(body:has(dialog[open])) {
    overflow: hidden;
  }
</style>
