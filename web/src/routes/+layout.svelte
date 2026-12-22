<script lang="ts">
  import '@fontsource-variable/inter';
  import '#lib/theme.css';
  import '#lib/app.css';
  import type { LayoutProps } from './$types';

  let { children }: LayoutProps = $props();
</script>

{@render children()}
