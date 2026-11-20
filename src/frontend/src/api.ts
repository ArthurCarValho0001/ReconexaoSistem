// Consulta autenticada simples, com tempo limite. Respostas são validadas por quem chama.
export async function getJson(path: string, signal: AbortSignal): Promise<Response> {
  return fetch(path, { credentials: 'same-origin', signal, headers: { Accept: 'application/json' } });
}

export function withTimeout(milliseconds = 10000) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), milliseconds);
  return { signal: controller.signal, cancel: () => { clearTimeout(timer); controller.abort(); }, done: () => clearTimeout(timer) };
}

export const integer = (value: unknown): value is number => typeof value === 'number' && Number.isSafeInteger(value);
