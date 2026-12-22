<script lang="ts">
  import Icon from './Icon.svelte';

  let { label, value = $bindable() }: { label: string; value: number | null } = $props();

  const name = $props.id();
  const halfStars = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];
  const star =
    'M12 2.5 L14.9 8.6 L21.5 9.4 L16.6 14 L17.9 20.6 L12 17.3 L6.1 20.6 L7.4 14 L2.5 9.4 L9.1 8.6 Z';
</script>

<fieldset>
  <legend>{label}</legend>
  <div class="row">
    {#each halfStars as half (half)}
      <label class={{ lit: value !== null && value >= half }}>
        <input class="visually-hidden" type="radio" {name} value={half} bind:group={value} />
        <span class="visually-hidden">{half / 2} {half === 2 ? 'star' : 'stars'}</span>
        <svg viewBox="{half % 2 ? 0 : 12} 0 12 24" width="24" height="48" aria-hidden="true">
          <path d={star} />
        </svg>
      </label>
    {/each}
    <button
      type="button"
      class="icon-button secondary"
      aria-label="Clear {label} score"
      onclick={() => (value = null)}
    >
      <Icon name="close" size={16} />
    </button>
  </div>
</fieldset>

<style>
  .row {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
  }

  label {
    position: relative;
    width: 24px;
    height: 48px;
    cursor: pointer;
  }

  label:has(:focus-visible) {
    border-radius: 6px;
    outline: 2px solid var(--accent);
  }

  svg {
    display: block;
  }

  path {
    fill: none;
    stroke: var(--secondary-label);
    stroke-linejoin: round;
  }

  .lit path {
    fill: var(--accent-text);
    stroke: var(--accent-text);
  }
</style>
