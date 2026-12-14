import { useCallback, useEffect, useRef, useState } from 'react';
import { ReportsPanel } from './ReportsPanel';
import { PointsPanel } from './PointsPanel';
import { NativeStudentInstrument } from './NativeFormsPanel';

type Session = { id: string; email: string; role: 'aluno' | 'admin' };
type Entry = { initialCompleted: boolean; status: 'initial_not_configured' | 'initial_required' | 'completed'; nativeInitial: { id: string; title: string; available: boolean } | null };
const record = (value: unknown): value is Record<string, unknown> => typeof value === 'object' && value !== null;
function validEntry(value: unknown): value is Entry {
  if (!record(value) || typeof value.initialCompleted !== 'boolean' || !['initial_not_configured', 'initial_required', 'completed'].includes(String(value.status)) || value.initialCompleted !== (value.status === 'completed')) return false;
  const initial = value.nativeInitial;
  if (initial != null && (!record(initial) || typeof initial.id !== 'string' || !initial.id || typeof initial.title !== 'string' || typeof initial.available !== 'boolean')) return false;
  return value.status === 'initial_required' ? initial != null : initial == null;
}
export function StudentEntryPanel({ session, onSessionExpired }: { session: Session; onSessionExpired: () => void }) {
  const [entry, setEntry] = useState<Entry | null>(null);
  const [error, setError] = useState('');
  const [openNative, setOpenNative] = useState<string | null>(null);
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
  if (openNative) return <NativeStudentInstrument id={openNative} onSessionExpired={onSessionExpired} onBack={() => { setOpenNative(null); void refresh(); }} />;
  return <>
    {entry?.initialCompleted && <PointsPanel onSessionExpired={onSessionExpired} />}
    <section className="entry-panel" aria-labelledby="entry-title">
      <h3 id="entry-title">Questionário inicial</h3>
      {error && <p className="auth-error" role="alert">{error}</p>}
      {!entry && !error && <p role="status">Conferindo a liberação…</p>}
      {entry?.initialCompleted ? <p role="status">Inicial concluído. Seus questionários e atividades estão na seção Formulários.</p> : <>
        <p>Conclua o questionário inicial para acessar as demais funcionalidades. Sua conta, ajuda e regularização de acesso continuam disponíveis.</p>
        {entry?.status === 'initial_not_configured' && <p>O questionário inicial ainda não foi disponibilizado. Procure a administração.</p>}
        {entry?.nativeInitial && <><p>{entry.nativeInitial.title}</p><button type="button" disabled={!entry.nativeInitial.available} onClick={() => setOpenNative(entry.nativeInitial!.id)}>Responder inicial no Reconexão</button>{!entry.nativeInitial.available && <p>Aguarde a disponibilidade do questionário no Reconexão ou procure a administração.</p>}</>}
      </>}
      <button type="button" onClick={() => void refresh()}>Atualizar liberação</button>
    </section>
    <section className="entry-panel" aria-labelledby="entry-help-title">
      <h3 id="entry-help-title">Ajuda e regularização de acesso</h3>
      <p>Se precisar de ajuda para responder ao inicial ou regularizar seu acesso, procure a administração.</p>
    </section>
    {entry?.initialCompleted && <ReportsPanel session={session} onSessionExpired={onSessionExpired} />}
  </>;
}
