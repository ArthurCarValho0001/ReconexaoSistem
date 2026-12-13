import { useCallback, useEffect, useRef, useState } from 'react';
import { getJson, withTimeout } from './api';

// Devolutiva do 3FM com Propósito para o próprio aluno. Nunca exibe respostas brutas.
export type ThreeFmScore = { key: string; name: string; display: string; band: string; bandIndex: number; text: string; roundedAtBoundary: boolean };
export type ThreeFmResultView = {
  dimensions: ThreeFmScore[]; pillars: ThreeFmScore[];
  highlights: { pillars: string[]; dimensions: string[] }; opportunities: { pillars: string[]; dimensions: string[] };
};
type Completed = { status: 'completed'; title: string; versionNumber: number; completedAt: string; pointsAwarded: number; result: ThreeFmResultView };
type Pending = { status: 'pending'; registrationId: string; available: boolean; reason: string | null };
type Simple = { status: 'not_configured' | 'unavailable' | 'processing' };
type State = Completed | Pending | Simple;

const record = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null;
const keys = (value: unknown) => Array.isArray(value) && value.every(item => typeof item === 'string');
const score = (value: unknown) => record(value) && typeof value.key === 'string' && typeof value.name === 'string' &&
  typeof value.display === 'string' && /^\d{1,3}\.\d{2}$/.test(value.display) && typeof value.band === 'string' &&
  Number.isInteger(value.bandIndex) && typeof value.text === 'string' && typeof value.roundedAtBoundary === 'boolean';
export function validResult(value: unknown): value is ThreeFmResultView {
  return record(value) && Array.isArray(value.dimensions) && value.dimensions.every(score) && Array.isArray(value.pillars) &&
    value.pillars.every(score) && record(value.highlights) && keys(value.highlights.pillars) && keys(value.highlights.dimensions) &&
    record(value.opportunities) && keys(value.opportunities.pillars) && keys(value.opportunities.dimensions);
}
function validState(value: unknown): value is State {
  if (!record(value)) return false;
  if (value.status === 'completed') return typeof value.title === 'string' && Number.isInteger(value.versionNumber) &&
    typeof value.completedAt === 'string' && Number.isFinite(Date.parse(value.completedAt)) && Number.isInteger(value.pointsAwarded) && validResult(value.result);
  if (value.status === 'pending') return typeof value.registrationId === 'string' && typeof value.available === 'boolean' &&
    (value.reason === null || typeof value.reason === 'string');
  return value.status === 'not_configured' || value.status === 'unavailable' || value.status === 'processing';
}

export const percent = (display: string) => display.replace('.', ',') + '%';
const bandColors = ['#a9cfc0', '#74a990', '#578b67', '#246e6b', '#082e56'];
export const bandColor = (index: number) => bandColors[Math.min(Math.max(index, 0), bandColors.length - 1)];
const reasons: Record<string, string> = {
  google_disabled: 'A integração com o Google Forms está indisponível no momento.',
  access_required: 'Seu acesso aos conteúdos precisa ser regularizado para responder ao 3FM.',
  google_link_required: 'Vincule sua conta Google antes de responder ao 3FM.',
  form_unavailable: 'O formulário ainda não está disponível. Procure a administração.',
};

export function ThreeFmRadar({ pillars }: { pillars: ThreeFmScore[] }) {
  const size = 320; const center = size / 2; const radius = 104;
  const angle = (index: number) => -Math.PI / 2 + index * (2 * Math.PI / pillars.length);
  const point = (index: number, value: number) => [center + Math.cos(angle(index)) * radius * value / 100, center + Math.sin(angle(index)) * radius * value / 100];
  const polygon = pillars.map((pillar, index) => point(index, Number(pillar.display)).map(n => n.toFixed(1)).join(',')).join(' ');
  const summary = pillars.map(pillar => `${pillar.name}: ${percent(pillar.display)}, ${pillar.band}`).join('; ');
  return <figure className="tfm-radar">
    <svg viewBox={`0 0 ${size} ${size}`} role="img" aria-labelledby="tfm-radar-title tfm-radar-desc">
      <title id="tfm-radar-title">Gráfico radar dos quatro pilares</title>
      <desc id="tfm-radar-desc">{summary}</desc>
      {[20, 40, 60, 80, 100].map(level => <polygon key={level} className="tfm-grid"
        points={pillars.map((_, index) => point(index, level).map(n => n.toFixed(1)).join(',')).join(' ')} />)}
      {pillars.map((pillar, index) => { const [x, y] = point(index, 100); return <line key={pillar.key} className="tfm-axis" x1={center} y1={center} x2={x} y2={y} />; })}
      <polygon className="tfm-area" points={polygon} />
      {pillars.map((pillar, index) => { const [x, y] = point(index, Number(pillar.display)); return <circle key={pillar.key} cx={x} cy={y} r={4} className="tfm-dot" />; })}
      {pillars.map((pillar, index) => {
        const [x, y] = point(index, 124);
        return <text key={pillar.key} x={x} y={y} textAnchor={Math.abs(x - center) < 2 ? 'middle' : x > center ? 'start' : 'end'} dominantBaseline="middle" className="tfm-label">
          <tspan x={x} dy="-0.4em">{pillar.name}</tspan><tspan x={x} dy="1.2em" className="tfm-label-value">{percent(pillar.display)}</tspan>
        </text>;
      })}
    </svg>
    <figcaption className="small">Cada anel corresponde a 20 pontos percentuais. Os valores também aparecem nas barras abaixo.</figcaption>
  </figure>;
}

export function ThreeFmBars({ scores, label }: { scores: ThreeFmScore[]; label: string }) {
  return <ul className="tfm-bars" aria-label={label}>{scores.map(item => <li key={item.key}>
    <div className="tfm-bar-head"><strong>{item.name}</strong><span>{percent(item.display)} · <span className="tag">{item.band}</span></span></div>
    <div className="tfm-bar" aria-hidden="true"><span style={{ width: `${Math.min(100, Number(item.display))}%`, background: bandColor(item.bandIndex) }} /></div>
    {item.roundedAtBoundary && <p className="small">O valor exibido foi arredondado para duas casas decimais. O resultado exato ficou um pouco abaixo desse limite e, por isso, a classificação é {item.band}.</p>}
  </li>)}</ul>;
}

function names(scores: ThreeFmScore[], selected: string[]) {
  return scores.filter(item => selected.includes(item.key)).map(item => item.name).join(', ');
}

export function ThreeFmResultBody({ result }: { result: ThreeFmResultView }) {
  const allEqual = result.highlights.pillars.length === result.pillars.length;
  return <>
    <div className="tfm-overview">
      <section aria-labelledby="tfm-map-title">
        <h4 id="tfm-map-title">Mapa de desenvolvimento</h4>
        <ThreeFmRadar pillars={result.pillars} />
      </section>
      <section aria-labelledby="tfm-pillars-title">
        <h4 id="tfm-pillars-title">Pilares</h4>
        <ThreeFmBars scores={result.pillars} label="Resultados dos pilares" />
        <div className="tfm-highlights">
          {allEqual ? <p><strong>Pilares em equilíbrio:</strong> todos os pilares tiveram o mesmo resultado.</p> : <>
            <p><strong>Principais destaques:</strong> {names(result.pillars, result.highlights.pillars)}</p>
            <p><strong>Oportunidades de desenvolvimento:</strong> {names(result.pillars, result.opportunities.pillars)}</p>
          </>}
        </div>
      </section>
    </div>
    <section aria-labelledby="tfm-dimensions-title">
      <h4 id="tfm-dimensions-title">Resultados das cinco dimensões</h4>
      <ThreeFmBars scores={result.dimensions} label="Resultados das dimensões" />
      {result.highlights.dimensions.length < result.dimensions.length && <div className="tfm-highlights">
        <p><strong>Dimensões em destaque:</strong> {names(result.dimensions, result.highlights.dimensions)}</p>
        <p><strong>Dimensões com mais espaço para crescer:</strong> {names(result.dimensions, result.opportunities.dimensions)}</p>
      </div>}
    </section>
    <section aria-labelledby="tfm-feedback-title">
      <h4 id="tfm-feedback-title">Devolutivas</h4>
      <ul className="report-list">{result.pillars.concat(result.dimensions).map(item => <li className="report-entry" key={item.key + item.name}>
        <strong>{item.name} · {item.band}</strong><p className="learning-text">{item.text}</p>
      </li>)}</ul>
    </section>
  </>;
}

export function ThreeFmReport({ onSessionExpired }: { onSessionExpired: () => void }) {
  const [state, setState] = useState<State | null>(null);
  const [error, setError] = useState('');
  const [blocked, setBlocked] = useState('');
  const [opening, setOpening] = useState(false);
  const alive = useRef(true);

  const load = useCallback(async () => {
    const request = withTimeout();
    setError(''); setBlocked('');
    try {
      const response = await getJson('/api/student/3fm', request.signal);
      if (!alive.current) return;
      if (response.status === 401) { onSessionExpired(); return; }
      if (response.status === 403) {
        const body = await response.json().catch(() => ({})) as { status?: string };
        setState(null);
        setBlocked(body.status === 'initial_required' ? 'Conclua o questionário inicial para acessar o 3FM com Propósito.' : 'O 3FM não está disponível para esta conta.');
        return;
      }
      if (!response.ok) throw new Error('unavailable');
      const data: unknown = await response.json();
      if (!validState(data)) throw new Error('invalid');
      if (alive.current) setState(data);
    } catch {
      if (alive.current) { setState(null); setError('Não foi possível carregar o 3FM agora. Tente novamente em instantes.'); }
    } finally { request.done(); }
  }, [onSessionExpired]);

  useEffect(() => { alive.current = true; void load(); return () => { alive.current = false; }; }, [load]);

  async function open(registrationId: string) {
    if (opening) return;
    setOpening(true); setError('');
    const request = withTimeout();
    try {
      const response = await getJson(`/api/student/forms/${encodeURIComponent(registrationId)}/open`, request.signal);
      if (response.status === 401) { onSessionExpired(); return; }
      if (!response.ok) { await load(); throw new Error('unavailable'); }
      const data = await response.json() as { formUrl?: unknown };
      const url = new URL(String(data.formUrl));
      if (url.protocol !== 'https:' || url.hostname !== 'docs.google.com' || !url.pathname.startsWith('/forms/')) throw new Error('invalid');
      if (alive.current) window.location.assign(url.href);
    } catch {
      if (alive.current) setError('O formulário não está disponível agora. Atualize a página e confira seu vínculo Google.');
    } finally { request.done(); if (alive.current) setOpening(false); }
  }

  return <section className="panel tfm" aria-labelledby="tfm-title" aria-busy={!state && !error && !blocked}>
    <div className="tfm-head">
      <div>
        <div className="eyebrow">Instrumento de autoconhecimento</div>
        <h3 id="tfm-title">3FM com Propósito</h3>
      </div>
      {state?.status === 'completed' && <span className="tag">Versão {state.versionNumber}</span>}
    </div>
    <p className="small">Ferramenta educacional de autoconhecimento. Não é diagnóstico, avaliação clínica nem prova de aprovação ou reprovação.</p>
    {error && <div><p className="auth-error" role="alert">{error}</p><button type="button" onClick={() => { void load(); }}>Tentar novamente</button></div>}
    {blocked && <p role="status">{blocked}</p>}
    {!state && !error && !blocked && <p role="status">Carregando o 3FM…</p>}
    {state?.status === 'not_configured' && <p role="status">O 3FM com Propósito ainda não foi disponibilizado.</p>}
    {state?.status === 'unavailable' && <p role="status">O 3FM com Propósito está em preparação e ainda não pode ser respondido.</p>}
    {state?.status === 'processing' && <p role="status">Sua resposta foi recebida e o resultado está sendo processado. Atualize em alguns minutos.</p>}
    {state?.status === 'pending' && <div>
      <p>Responda às perguntas no Google Forms com a sua conta Google vinculada. Depois do envio, o resultado aparece aqui após a importação.</p>
      <p>A conclusão válida concede 10 pontos, uma única vez, independentemente do resultado.</p>
      <button type="button" disabled={opening || !state.available} onClick={() => { void open(state.registrationId); }}>Responder ao 3FM</button>
      <button type="button" className="secondary" disabled={opening} onClick={() => { void load(); }}>Atualizar</button>
      {!state.available && state.reason && <p role="status">{reasons[state.reason] ?? 'O formulário ainda não está disponível.'}</p>}
    </div>}
    {state?.status === 'completed' && <div>
      <p className="tfm-meta">{state.title && <><strong>{state.title}</strong> · </>}Concluído em {new Date(state.completedAt).toLocaleString('pt-BR', { timeZone: 'America/Sao_Paulo', dateStyle: 'short', timeStyle: 'short' })} (Brasília)</p>
      <p className="alert" role="status">{state.pointsAwarded === 10 ? '+10 pontos confirmados pela conclusão do 3FM.' : 'Pontuação da conclusão em processamento.'}</p>
      <ThreeFmResultBody result={state.result} />
    </div>}
  </section>;
}
