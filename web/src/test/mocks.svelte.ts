import type { page as realPage } from '$app/state';

/** Stands in for `page` from $app/state: tests change the address through it. */
export const page = $state({
  url: new URL('http://localhost/'),
  params: {} as Record<string, string>,
  status: 200,
  error: null as { message: string } | null,
}) as unknown as { -readonly [Key in keyof typeof realPage]: (typeof realPage)[Key] };

export function visit(path: string, params: Record<string, string> = {}): void {
  page.url = new URL(path, 'http://localhost');
  page.params = params;
}
