import { useState } from 'react';
import { learningError, LoadMessage, mutateLearning, useLearning } from './learningApi';

type Summary = {
  adapterAvailable: boolean;
  counts: { status: string; count: number }[];
  retries: { id: string; kind: string; attempts: number; nextAttemptAt: string }[];
};
const kinds: Record<string, string> = {
  activation: 'Convite de ativação', expires_soon: 'Aviso prévio de vencimento', expired: 'Aviso de vencimento',
};
const labels: Record<string, string> = {
  pending: 'Aguardando processamento', retry: 'Aguardando nova tentativa',
  delivered: 'Aceitos pelo provedor', captured_local: 'Capturados em simulação local', cancelled: 'Sem envio por perda de elegibilidade',
};

export function NotificationPanel({ onSessionExpired }: { onSessionExpired: () => void }) {
  const { data, error, reload } = useLearning<Summary>('/api/admin/notifications', onSessionExpired);
  const [busy, setBusy] = useState(false);
  const [feedback, setFeedback] = useState('');
  const [failure, setFailure] = useState('');
  async function process(action: 'process' | 'retry') {
    if (busy) return;
    setBusy(true); setFailure(''); setFeedback('');
    try {
      const result = await mutateLearning<{ processed: number }>('/api/admin/notifications/' + action, {});
      setFeedback(`Agenda verificada. Mensagens processadas neste ciclo: ${result.processed}.`);
      reload();
    } catch (reason) { setFailure(learningError(reason, onSessionExpired)); }
    finally { setBusy(false); }
  }
  if (!data) return <LoadMessage error={error} reload={reload} />;
  return <section className="panel">
    <h2>Notificações por e-mail</h2>
    {!data.adapterAvailable && <p>O transporte de e-mail está indisponível. As mensagens aguardam na fila.</p>}
    {data.counts.length === 0 ? <p>Nenhuma mensagem registrada.</p> :
      <ul className="learning-list">{data.counts.map(item => <li key={item.status}>{labels[item.status] ?? item.status}: {item.count}</li>)}</ul>}
    {!!data.retries?.length && <details><summary>Próximas tentativas de entrega (até 20)</summary>
      <ul>{data.retries.map(item => <li key={item.id}>{kinds[item.kind] ?? item.kind} · Tentativas realizadas: {item.attempts}
        {' · '}Próxima tentativa: <time dateTime={item.nextAttemptAt}>{new Date(item.nextAttemptAt)
          .toLocaleString('pt-BR', { timeZone: 'America/Sao_Paulo' })} (Brasília)</time></li>)}</ul>
    </details>}
    <div className="learning-actions">
      <button type="button" disabled={busy} onClick={() => void process('process')}>Processar agenda</button>
      {data.adapterAvailable && data.counts.some(item => item.status === 'retry') &&
        <button type="button" disabled={busy} onClick={() => void process('retry')}>Repetir tentativas pendentes</button>}
    </div>
    {feedback && <p role="status">{feedback}</p>}
    {failure && <p role="alert">{failure}</p>}
  </section>;
}
