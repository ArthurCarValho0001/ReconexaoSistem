import { useEffect, useState } from 'react';
import { getJson, integer, withTimeout } from './api';

type Entry = { id: string; label: string; points: number; grantedAt: string };
type Summary = { balance: number; target: number; recent: Entry[] };

const percentFormat = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 1 });
const dateFormat = new Intl.DateTimeFormat('pt-BR', { timeZone: 'America/Sao_Paulo', dateStyle: 'short' });

function isSummary(value: unknown): value is Summary {
  if (!value || typeof value !== 'object') return false;
  const data = value as Record<string, unknown>;
  return integer(data.balance) && data.balance >= 0 && integer(data.target) && data.target > 0 &&
    Array.isArray(data.recent) && data.recent.length <= 20 && data.recent.every(item => item && typeof item === 'object' &&
      typeof item.id === 'string' && typeof item.label === 'string' && integer(item.points) &&
      typeof item.grantedAt === 'string' && Number.isFinite(Date.parse(item.grantedAt)));
}

export function progress(balance: number, target: number) {
  const percent = Math.min(100, Math.max(0, balance / target * 100));
  return { percent, remaining: Math.max(target - balance, 0) };
}

export function PointsPanel({ onSessionExpired }: { onSessionExpired: () => void }) {
  const [summary, setSummary] = useState<Summary | null>(null);
  const [state, setState] = useState<'loading' | 'error' | 'ready'>('loading');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    const request = withTimeout();
    setState('loading');
    async function load() {
      try {
        const response = await getJson('/api/pontos/meus', request.signal);
        if (!active) return;
        if (response.status === 401) { onSessionExpired(); return; }
        if (!response.ok) throw new Error('unavailable');
        const data: unknown = await response.json();
        if (!active) return;
        if (!isSummary(data)) throw new Error('invalid');
        setSummary(data); setState('ready');
      } catch { if (active) setState('error'); }
      finally { request.done(); }
    }
    void load();
    return () => { active = false; request.cancel(); };
  }, [attempt, onSessionExpired]);

  let body;
  if (state === 'loading') body = <p role="status">Carregando seus pontos…</p>;
  else if (state === 'error' || !summary) body = <div role="alert">
    <p>Não foi possível carregar seus pontos.</p>
    <button type="button" className="btn btn-light btn-sm" onClick={() => setAttempt(value => value + 1)}>Tentar novamente</button>
  </div>;
  else {
    const { percent, remaining } = progress(summary.balance, summary.target);
    const percentText = percentFormat.format(percent);
    body = <>
      <p className="points-balance"><strong>{summary.balance}</strong> pontos <span className="small">— saldo do seu extrato</span></p>
      <p>Meta: {summary.target} pontos para acessar o Reconexão II, sem novo pagamento.</p>
      <div className="progress points-progress" role="progressbar" aria-label="Avanço por pontos até o Reconexão II"
        aria-valuemin={0} aria-valuemax={summary.target} aria-valuenow={Math.min(summary.target, summary.balance)}
        aria-valuetext={`${summary.balance} pontos; ${percentText}% da meta`}>
        <span style={{ width: `${percent}%` }} />
      </div>
      <p>{percentText}% da meta • {remaining === 0
        ? <><strong>Meta de pontos atingida.</strong> A liberação do Reconexão II é confirmada pela plataforma.</>
        : remaining === 1 ? 'Falta 1 ponto para a meta.' : `Faltam ${remaining} pontos para a meta.`}</p>
      {summary.recent.length === 0 && <p>Nenhum ponto registrado até agora.</p>}
      {summary.recent.length > 0 && <div className="points-recent">
        <h3>Últimas pontuações</h3>
        <ul className="list">{summary.recent.map(entry => <li key={entry.id} className="list-item">
          <div><strong>{entry.label}</strong><p><time dateTime={entry.grantedAt}>{dateFormat.format(new Date(entry.grantedAt))}</time></p></div>
          <span className="tag green">+{entry.points}</span>
        </li>)}</ul>
      </div>}
    </>;
  }

  return <section className="panel own-points" aria-labelledby="own-points-title" aria-busy={state === 'loading'}>
    <h2 id="own-points-title">Seus pontos</h2>
    {body}
    <details className="points-rules">
      <summary>Como ganhar pontos</summary>
      <p>O primeiro clique no grupo da comunidade vale 10 pontos. O acesso pelo link de cada live também vale 10 pontos.</p>
      <p>Em aulas e gravações, assistir a 40% de trechos únicos vale 10 pontos por conteúdo. Repetir o mesmo trecho não aumenta o progresso.</p>
      <p>Questionários elegíveis concedem <strong>10 pontos</strong> pela primeira conclusão válida da atividade. O Reconexão Day concede pontos uma vez por dia de Brasília.</p>
    </details>
  </section>;
}
