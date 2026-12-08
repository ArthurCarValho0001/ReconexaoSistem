import { useEffect, useState } from 'react';
import { getJson, withTimeout } from './api';

const messages: Record<string, string> = {
  invalid_community_url: 'Informe um link de convite de grupo de chat.whatsapp.com.',
  access_required: 'Seu acesso aos conteúdos precisa ser regularizado.',
  invalid_module: 'Confira o título, o nível e a ordem do módulo.',
  invalid_lesson: 'Confira a aula e seu estado de publicação.',
  file_not_available: 'O arquivo privado precisa estar disponível antes da publicação.',
  class_full: 'A turma atingiu o limite de vagas.',
  capacity_below_enrollment: 'A capacidade deve comportar as alocações existentes.',
  additional_allocation_pending_policy: 'O aluno já está em outra turma. A regra de realocação ainda precisa ser definida.',
  invalid_meeting: 'Confira a janela de acesso e informe um link HTTPS do Google Meet ou Zoom.',
  published_audience_locked: 'A reunião publicada mantém a turma original.',
  grant_calendar_pending: 'A data de vencimento deste período precisa de confirmação.',
};

export class LearningError extends Error {
  constructor(public status: number, message: string) { super(message); }
}

async function checked<T>(response: Response): Promise<T> {
  if (response.ok) return await response.json() as T;
  const body = await response.json().catch(() => ({})) as { status?: string };
  const message = messages[body.status ?? ''] ?? (response.status === 403
    ? 'Operação indisponível para esta conta ou fora da janela de acesso.'
    : response.status === 404 ? 'Registro ou conta de aluno não encontrado.'
    : response.status === 409 ? 'A operação conflita com o estado atual. Atualize a página.'
    : 'Não foi possível concluir a operação. Tente novamente.');
  throw new LearningError(response.status, message);
}

export async function mutateLearning<T>(path: string, payload: unknown): Promise<T> {
  const request = withTimeout();
  try {
    const { token } = await checked<{ token: string }>(await getJson('/api/auth/csrf', request.signal));
    return await checked<T>(await fetch(path, {
      method: 'POST', credentials: 'same-origin', signal: request.signal,
      headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token }, body: JSON.stringify(payload),
    }));
  } finally { request.done(); }
}

export async function readLearning<T>(path: string, signal: AbortSignal): Promise<T> {
  return checked<T>(await getJson(path, signal));
}

export function learningError(error: unknown, onSessionExpired: () => void) {
  if (error instanceof LearningError && error.status === 401) { onSessionExpired(); return ''; }
  return error instanceof LearningError ? error.message : 'Não foi possível acessar o serviço. Tente novamente.';
}

export function useLearning<T>(path: string, onSessionExpired: () => void) {
  const [result, setResult] = useState<{ path: string; data: T }>();
  const [error, setError] = useState('');
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    let active = true;
    const request = withTimeout();
    setError('');
    void readLearning<T>(path, request.signal).then(data => {
      if (active) setResult({ path, data });
    }).catch((reason: unknown) => {
      if (!active) return;
      setResult(undefined);
      setError(learningError(reason, onSessionExpired));
    }).finally(request.done);
    return () => { active = false; request.cancel(); };
  }, [path, attempt, onSessionExpired]);
  return { data: result?.path === path ? result.data : undefined, error, reload: () => setAttempt(value => value + 1) };
}

export function LoadMessage({ error, reload }: { error: string; reload: () => void }) {
  return error ? <div className="panel"><p role="alert">{error}</p><button type="button" onClick={reload}>Tentar novamente</button></div>
    : <p role="status">Carregando…</p>;
}

export const formatBrasilia = (value: string) => new Intl.DateTimeFormat('pt-BR', {
  dateStyle: 'short', timeStyle: 'short', timeZone: 'America/Sao_Paulo',
}).format(new Date(value));
