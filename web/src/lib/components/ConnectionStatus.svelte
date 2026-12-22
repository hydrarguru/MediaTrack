<script lang="ts">
  import { api } from '#lib/api.ts';

  const interval = 30_000;

  let healthy = $state<boolean>();

  $effect(() => {
    let active = true;
    const check = async () => {
      const result = await api.isHealthy();
      if (active) healthy = result;
    };
    void check();
    const timer = setInterval(check, interval);
    return () => {
      active = false;
      clearInterval(timer);
    };
  });
</script>

<p role="status" class="caption">
  <span class={['dot', { online: healthy === true, offline: healthy === false }]}></span>
  {healthy === undefined ? 'Checking…' : healthy ? 'Connected' : 'API unavailable'}
</p>

<style>
  p {
    display: flex;
    align-items: center;
    gap: 8px;
  }

  .dot {
    width: 8px;
    height: 8px;
    border-radius: 50%;
    background: var(--secondary-label);
  }

  .online {
    background: var(--status-online);
  }

  .offline {
    background: var(--destructive);
  }
</style>
