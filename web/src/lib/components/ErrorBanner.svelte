<script lang="ts">
  import Icon from './Icon.svelte';

  let { message }: { message: string | null } = $props();
</script>

{#if message}
  <div role="alert">
    <Icon name="alert" />
    <p>{message}</p>
  </div>
{/if}

<style>
  div {
    display: flex;
    gap: 8px;
    padding: 12px;
    border-radius: var(--radius-cell);
    background: var(--cell);
    color: var(--destructive-text);
  }

  p {
    min-width: 0;
  }
</style>
