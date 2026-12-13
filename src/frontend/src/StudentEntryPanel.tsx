import { useCallback, useEffect, useRef, useState } from 'react';
import { ReportsPanel } from './ReportsPanel';
import { PointsPanel } from './PointsPanel';
import { NativeStudentInstrument } from './NativeFormsPanel';

type Session = { id: string; email: string; role: 'aluno' | 'admin' };
type Form = { activityId: string; registrationId: string; version: number; available: boolean; formUrl: string | null };
type FollowUp = Form & { availableAt: string | null; completed: boolean; reason?: string | null };
type Entry = { nativeInitial?: { id: string; title: string; available: boolean } | null; initialCompleted: boolean; status: string; initial: Form | null; followUps: FollowUp[];
  day?: { date: string; completed: boolean; forms: Form[] } | null; exercises?: (Form & { completed: boolean })[] };

const record = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null;
function validForm(value: unknown): boolean {
  if (!record(value) || typeof value.activityId !== 'string' || !value.activityId || typeof value.registrationId !== 'string' || !value.registrationId ||
    !Number.isInteger(value.version) || (value.version as number) < 1 || typeof value.available !== 'boolean') return false;
  if (!value.available) return value.formUrl === null;
  if (typeof value.formUrl !== 'string') return false;
  try { const url = new URL(value.formUrl); return url.protocol === 'https:' && url.hostname === 'docs.google.com' && url.pathname.startsWith('/forms/'); }
  catch { return false; }
}
function validEntry(value: unknown): value is Entry {
  if (!record(value) || typeof value.initialCompleted !== 'boolean' || !['initial_not_configured', 'initial_required', 'completed'].includes(String(value.status)) ||
    value.initialCompleted !== (value.status === 'completed') || (value.initial !== null && !validForm(value.initial)) || !Array.isArray(value.followUps)) return false;
  if (value.status === 'initial_not_configured' && value.initial !== null || value.status === 'initial_required' && value.initial === null && value.nativeInitial == null) return false;
  if (value.nativeInitial != null && (!record(value.nativeInitial) || typeof value.nativeInitial.id !== 'string' || typeof value.nativeInitial.title !== 'string' || typeof value.nativeInitial.available !== 'boolean')) return false;
  if (value.day != null && (!value.initialCompleted || !record(value.day) || typeof value.day.date !== 'string' ||
    !/^\d{4}-\d{2}-\d{2}$/.test(value.day.date) || typeof value.day.completed !== 'boolean' ||
    !Array.isArray(value.day.forms) || !value.day.forms.every(validForm))) return false;
  if (value.exercises !== undefined && (!Array.isArray(value.exercises) || value.exercises.some((item: unknown) =>
    !record(item) || !validForm(item) || typeof item.completed !== 'boolean'))) return false;
  return value.followUps.every((form: unknown) => record(form) && validForm(form) && typeof form.completed === 'boolean' &&
    (form.availableAt === null || typeof form.availableAt === 'string' && Number.isFinite(Date.parse(form.availableAt))) &&
    (form.reason === undefined || form.reason === null || typeof form.reason === 'string') && !(form.available && form.completed));
}

export function StudentEntryPanel({ session, onSessionExpired }: { session: Session; onSessionExpired: () => void }) {
  const [entry, setEntry] = useState<Entry | null>(null);
  const [error, setError] = useState('');
  const [nativeInitial, setNativeInitial] = useState<{ id: string; title: string; available: boolean } | null>(null);
  const [openNative, setOpenNative] = useState<string | null>(null);
  const [opening, setOpening] = useState(false);
  const alive = useRef(true);
  const refreshing = useRef(false);

  const refresh = useCallback(async () => {
    if (refreshing.current) return;
    refreshing.current = true;
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 10000);
    try {
      const response = await fetch('/api/student/entry', { credentials: 'same-origin', signal: controller.signal });
      if (!alive.current) return;
      if (response.status === 401) { onSessionExpired(); return; }
      if (!response.ok) throw new Error('entry_unavailable');
      const data: unknown = await response.json();
      if (!validEntry(data)) throw new Error('entry_invalid');
      if (alive.current) { setEntry(data); setError(''); }
      if (alive.current) setNativeInitial(data.initialCompleted ? null : data.nativeInitial ?? null);
    } catch {
      if (alive.current) { setEntry(null); setError('Não foi possível conferir a liberação. Tente novamente.'); }
    } finally { clearTimeout(timer); refreshing.current = false; }
  }, [onSessionExpired]);

  useEffect(() => {
    alive.current = true;
    void refresh();
    const timer = setInterval(() => { void refresh(); }, 15000);
    const focus = () => { void refresh(); };
    window.addEventListener('focus', focus);
    return () => { alive.current = false; clearInterval(timer); window.removeEventListener('focus', focus); };
  }, [refresh]);

  async function open(form: Form) {
    if (opening) return;
    setOpening(true); setError('');
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 10000);
    try {
      const response = await fetch(`/api/student/forms/${encodeURIComponent(form.registrationId)}/open`, { credentials: 'same-origin', signal: controller.signal });
      if (!alive.current) return;
      if (response.status === 401) { onSessionExpired(); return; }
      if (!response.ok) { await refresh(); throw new Error('form_unavailable'); }
      const data: { formUrl: string } = await response.json();
      const url = new URL(data.formUrl);
      if (url.protocol !== 'https:' || url.hostname !== 'docs.google.com' || !url.pathname.startsWith('/forms/')) throw new Error('invalid_form');
      if (alive.current) window.location.assign(url.href);
    } catch {
      if (alive.current) setError('O questionário não está disponível agora. Confira o vínculo Google e atualize a liberação.');
    } finally { clearTimeout(timer); if (alive.current) setOpening(false); }
  }

  if (openNative) return <NativeStudentInstrument id={openNative} onSessionExpired={onSessionExpired} onBack={() => { setOpenNative(null); void refresh(); }} />;
  return <>
    {entry?.initialCompleted && <PointsPanel onSessionExpired={onSessionExpired} />}
    <section className="google-panel" aria-labelledby="entry-title">
      <h3 id="entry-title">Questionário inicial</h3>
      {error && <p className="auth-error" role="alert">{error}</p>}
      {!entry && !error && <p role="status">Conferindo a liberação…</p>}
      {entry?.initialCompleted ? <p role="status">Inicial concluído. Relatos e acompanhamentos, quando disponíveis, aparecem abaixo.</p> : <>
        <p>Conclua o questionário inicial para acessar as demais funcionalidades. Conta, vínculo Google, ajuda e regularização de acesso continuam disponíveis.</p>
        {!nativeInitial && entry?.status === 'initial_not_configured' && <p>O questionário inicial ainda não foi disponibilizado. Procure a administração.</p>}
        {nativeInitial && <><p>{nativeInitial.title}</p><button type="button" disabled={!nativeInitial.available} onClick={() => setOpenNative(nativeInitial.id)}>Responder inicial no Reconexão</button>{!nativeInitial.available && <p>Aguarde a disponibilidade do questionário no Reconexão ou procure a administração.</p>}</>}
        {!nativeInitial && entry?.initial && <>
          <p>Versão {entry.initial.version}.</p>
          <button type="button" disabled={opening || !entry.initial.available} onClick={() => { if (entry.initial) void open(entry.initial); }}>Abrir questionário inicial</button>
          {!entry.initial.available && <p>Confira o vínculo Google. A abertura será liberada quando o questionário estiver disponível.</p>}
        </>}
      </>}
      <button type="button" disabled={opening} onClick={() => { void refresh(); }}>Atualizar liberação</button>
      {entry?.initialCompleted && entry.followUps.length > 0 && <div aria-labelledby="followups-title">
        <h4 id="followups-title">Acompanhamentos</h4>
        <ul className="report-list">{entry.followUps.map(form => <li className="report-entry" key={form.registrationId}>
          <strong>{form.activityId} · versão {form.version}</strong>
          {form.completed ? <p>Concluído.</p> : <>
            {form.availableAt && <p>Liberação em {new Date(form.availableAt).toLocaleString('pt-BR', { timeZone: 'America/Sao_Paulo' })} (Brasília).</p>}
            <button type="button" disabled={opening || !form.available} onClick={() => { void open(form); }}>Abrir acompanhamento</button>
            {!form.available && <p>{form.reason === 'calendar_time_resolution_required' ? 'A data de liberação precisa ser conferida pela administração.' : 'Aguarde a liberação e confira seu vínculo Google.'}</p>}
          </>}
        </li>)}</ul>
      </div>}
    </section>
    {entry?.day && <section className="panel" aria-labelledby="day-title">
      <h3 id="day-title">Reconexão Day</h3>
      <p>Disponível em {entry.day.date.split('-').reverse().join('/')} (Brasília).</p>
      {entry.day.completed && <p>Você já concluiu uma atividade do Day de hoje.</p>}
      {entry.day.forms.filter(form => form.available).map((form, index) => <p key={form.registrationId}>
        <button type="button" disabled={opening} onClick={() => { void open(form); }}>
          {entry.day!.forms.length === 1 ? 'Abrir Reconexão Day' : `Abrir formulário do Day ${index + 1}`}
        </button>
      </p>)}
      {!entry.day.completed && !entry.day.forms.some(form => form.available) &&
        <p>Confira o vínculo Google e atualize a liberação para abrir o questionário.</p>}
    </section>}
    {entry?.initialCompleted && !!entry.exercises?.length && <section className="panel" aria-labelledby="exercise-title">
      <h3 id="exercise-title">Exercícios independentes</h3>
      <ul className="learning-list">{entry.exercises.map(exercise => <li key={exercise.registrationId}>
        <strong>{exercise.activityId}</strong>
        {exercise.completed ? <p>Concluído.</p> : <div>
          <button type="button" disabled={opening || !exercise.available} onClick={() => void open(exercise)}>Abrir exercício</button>
        </div>}
      </li>)}</ul>
    </section>}
    <section className="google-panel" aria-labelledby="entry-help-title">
      <h3 id="entry-help-title">Ajuda e regularização de acesso</h3>
      <p>Se precisar de ajuda para vincular sua conta, responder ao inicial ou regularizar seu acesso, procure a administração.</p>
    </section>
    {entry?.initialCompleted && <ReportsPanel session={session} onSessionExpired={onSessionExpired} />}
  </>;
}
