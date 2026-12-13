import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { LoadMessage, useLearning } from './learningApi';

type Session = { id: string; role: 'aluno' | 'admin' };
type Candidate = { id: string; purpose: 'link' | 'owner'; status: string; email: string | null; expiresAt: string };
type FormEntry = { id: string; formId: string; activityId: string; version: number; kind: string; dayDate?: string | null;
  moduleId?: string | null; lessonId?: string | null; status: string; lastSyncAt: string | null; lastError: string | null };
type Imported = { id: string; state: string; associatedUserId: string | null; author: { id: string; email: string } | null; submittedAt: string; response: { answers?: Record<string, { textAnswers?: { answers?: { value: string }[] } }> } };
type ResponsePage = { items: Imported[]; nextCursor: string | null };
const adminRoot = '/api/admin/google/forms';
function ExerciseLocation({ value, busy, onChange, onSessionExpired }: {
  value: string; busy: boolean; onChange: (value: string) => void; onSessionExpired: () => void;
}) {
  const { data, error, reload } = useLearning<{
    modules: { id: string; title: string; level: number }[];
    lessons: { id: string; moduleId: string; title: string; archived: boolean }[];
  }>('/api/admin/catalog', onSessionExpired);
  return <label>Local do exercício
    <select value={value} disabled={busy} onChange={event => onChange(event.target.value)}>
      <option value="">Independente</option>
      {data?.modules.map(module => <optgroup key={module.id} label={module.title}>
        <option value={'module:' + module.id}>Reconexão {module.level === 2 ? 'II' : 'I'} · {module.title}</option>
        {data.lessons.filter(lesson => lesson.moduleId === module.id && !lesson.archived).map(lesson =>
          <option key={lesson.id} value={'lesson:' + lesson.id}>Aula · {lesson.title}</option>)}
      </optgroup>)}
    </select>
    {error && <LoadMessage error={error} reload={reload} />}
  </label>;
}
const states: Record<string, string> = {
  catalog_unavailable: 'Atividade indisponível no catálogo na data do envio',
  access_required: 'Sem acesso vigente no instante do envio',
  active: 'Ativo', quarantined: 'Em quarentena', authorized: 'Autorizada', not_authorized: 'Não autorizada',
  reauthorization_required: 'Nova autorização necessária', revoked: 'Revogada', associated: 'Associada',
  before_registration: 'Enviada antes do cadastro do formulário', before_link: 'Enviada antes do vínculo',
  edited_policy_pending: 'Revisão preservada, sem substituir a conclusão válida', identity_ambiguous: 'Identidade sem comprovação suficiente',
  incomplete: 'Incompleta', outside_day: 'Enviada fora do dia permitido', invalid_timestamp: 'Horário de envio inválido',
  unlinked: 'Sem vínculo confirmado', pending: 'Pendente', complete: 'Completa',
  before_initial: 'Enviada antes da conclusão válida do inicial', followup_not_available: 'Enviada antes da liberação do acompanhamento',
  threefm_answers_invalid: 'Alternativas incompatíveis com a configuração 3FM publicada', methodology_unpublished: 'Aguardando publicação da configuração 3FM',
};
const describe = (state: string) => states[state] ?? state;

export function GooglePanel({ session, onSessionExpired }: { session: Session; onSessionExpired: () => void }) {
  const [placement, setPlacement] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [message, setMessage] = useState('');
  const [available, setAvailable] = useState(true);
  const [email, setEmail] = useState<string | null>(null);
  const [ownerStatus, setOwnerStatus] = useState('not_authorized');
  const [candidate, setCandidate] = useState<Candidate | null>(null);
  const [forms, setForms] = useState<FormEntry[]>([]);
  const formIdInput = useRef<HTMLInputElement>(null);
  const [formId, setFormId] = useState('');
  const [activityId, setActivityId] = useState('');
  const [version, setVersion] = useState(1);
  const [kind, setKind] = useState<'proof' | 'common' | 'initial' | 'followup' | 'day' | 'threefm'>('proof');
  const [dayDate, setDayDate] = useState('');
  const [confirmed, setConfirmed] = useState(false);
  const [revokeConfirmed, setRevokeConfirmed] = useState(false);
  const [selected, setSelected] = useState<string | null>(null);
  const [responses, setResponses] = useState<ResponsePage | null>(null);
  const alive = useRef(true);
  const controllers = useRef(new Set<AbortController>());
  const mutating = useRef(false);
  const initialAttempt = useRef(new URLSearchParams(window.location.search).get('googleAttempt'));

  const request = useCallback(async (path: string, body?: object) => {
    const controller = new AbortController();
    controllers.current.add(controller);
    const timeout = setTimeout(() => controller.abort(), 90000);
    try {
      const headers: Record<string, string> = {};
      if (body !== undefined) {
        const csrf = await fetch('/api/auth/csrf', { signal: controller.signal, credentials: 'same-origin' });
        if (!csrf.ok) throw new Error('Não foi possível validar a solicitação.');
        headers['X-CSRF-TOKEN'] = (await csrf.json()).token;
        headers['Content-Type'] = 'application/json';
      }
      const result = await fetch(path, { method: body === undefined ? 'GET' : 'POST', headers,
        body: body === undefined ? undefined : JSON.stringify(body), signal: controller.signal, credentials: 'same-origin' });
      if (!alive.current) throw new Error('cancelled');
      if (result.status === 401) { onSessionExpired(); throw new Error('Sua sessão terminou.'); }
      if (result.status === 503) {
        setAvailable(false);
        const failure = await result.json().catch(() => ({}));
        if (failure.title === 'Integração Google não configurada.') throw new Error('integration_disabled');
        throw new Error('Integração Google indisponível. Verifique a configuração local ou a autorização.');
      }
      if (result.status === 409) {
        const failure = await result.json().catch(() => ({}));
        if (!alive.current) throw new Error('cancelled');
        if (failure.status === 'attempt_unavailable') {
          setCandidate(null);
          throw new Error('Esta tentativa expirou ou já foi usada. Inicie uma nova autorização Google e confirme a conta assim que retornar.');
        }
        if (failure.status === 'owner_change_policy_pending')
          throw new Error('A conta escolhida é diferente da proprietária já registrada. A troca depende de uma decisão administrativa.');
        if (failure.status === 'link_exists_or_policy_pending')
          throw new Error('Já existe um vínculo Google que impede esta confirmação. Atualize o estado; a troca de vínculo depende de uma decisão administrativa.');
        throw new Error('A operação está em conflito. Atualize o estado antes de tentar novamente.');
      }
      if (!result.ok) throw new Error(result.status === 403 ? 'Você não tem permissão para esta operação.'
        : 'Não foi possível concluir. Confira a configuração e tente novamente.');
      return result;
    } finally { clearTimeout(timeout); controllers.current.delete(controller); }
  }, [onSessionExpired]);

  const refresh = useCallback(async () => {
    if (session.role === 'aluno') {
      const state = await (await request('/api/google/link')).json();
      if (alive.current) { setEmail(state.linked ? state.email : null); setAvailable(true); }
    } else {
      const state = await (await request(adminRoot + '/status')).json();
      const catalog = await (await request(adminRoot + '/catalog')).json();
      if (alive.current) { setOwnerStatus(state.status); setForms(catalog.items); setAvailable(true); }
    }
  }, [request, session.role]);

  useEffect(() => {
    alive.current = true;
    async function load() {
      try {
        await refresh();
        const id = initialAttempt.current;
        if (id && /^[0-9a-f-]{36}$/i.test(id)) {
          const data: Candidate = await (await request('/api/google/attempts/' + id)).json();
          if (alive.current) setCandidate(data);
        }
      } catch (failure) { if (alive.current) setError(failure instanceof Error && failure.message === 'integration_disabled' ? '' : failure instanceof Error ? failure.message : 'Falha de conexão.'); }
      finally {
        if (alive.current && initialAttempt.current) {
          const url = new URL(window.location.href); url.searchParams.delete('googleAttempt');
          window.history.replaceState(null, '', url.pathname + url.search + url.hash);
        }
      }
    }
    void load();
    return () => { alive.current = false; for (const controller of controllers.current) controller.abort(); };
  }, [refresh, request]);

  useEffect(() => {
    if (!candidate || candidate.status !== 'candidate') return;
    const expiresIn = Date.parse(candidate.expiresAt) - Date.now();
    const expire = () => setCandidate(current => current?.id === candidate.id
      ? { ...current, status: 'expired', email: null } : current);
    if (!Number.isFinite(expiresIn) || expiresIn <= 0) { expire(); return; }
    const timer = setTimeout(expire, expiresIn);
    return () => clearTimeout(timer);
  }, [candidate]);

  async function action(operation: () => Promise<void>) {
    if (mutating.current) return;
    mutating.current = true; setBusy(true); setError(''); setMessage('');
    try { await operation(); }
    catch (failure) { if (alive.current) setError(failure instanceof Error ? failure.message : 'Falha de conexão.'); }
    finally { mutating.current = false; if (alive.current) setBusy(false); }
  }

  async function start() {
    const route = session.role === 'admin' ? adminRoot + '/start' : '/api/google/link/start';
    const data = await (await request(route, {})).json();
    const url = new URL(data.authorizationUrl);
    if (url.protocol !== 'https:' || url.hostname !== 'accounts.google.com' || url.pathname !== '/o/oauth2/v2/auth')
      throw new Error('Endereço de autorização inválido.');
    if (alive.current) window.location.assign(url.href);
  }

  async function confirm() {
    if (!candidate || candidate.status !== 'candidate') return;
    await request('/api/google/attempts/' + candidate.id + '/confirm', {});
    if (!alive.current) return;
    setCandidate(null); await refresh();
    if (alive.current) setMessage('Conta Google confirmada. Isso não confirma envio de formulário.');
  }

  async function register(event: FormEvent) {
    event.preventDefault();
    await action(async () => {
      const [scope, parent] = placement.split(':');
      await request(adminRoot + '/catalog', { formId, activityId, version, kind, dayDate: kind === 'day' ? dayDate : null, operatorConfirmed: confirmed,
        moduleId: kind === 'common' && scope === 'module' ? parent : null,
        lessonId: kind === 'common' && scope === 'lesson' ? parent : null });
      if (!alive.current) return;
      setFormId(''); setActivityId(''); setDayDate(''); setPlacement(''); setConfirmed(false); await refresh();
      if (alive.current) setMessage(kind === 'proof' ? 'Formulário de prova cadastrado. Nenhuma resposta foi enviada.' : 'Questionário cadastrado. Nenhuma resposta foi enviada.');
    });
  }

  async function showResponses(id: string, after?: string) {
    const page: ResponsePage = await (await request(adminRoot + '/catalog/' + id + '/responses' + (after === undefined ? '' : '?after=' + after))).json();
    if (alive.current) { setSelected(id); setResponses(page); }
  }

  return <div className="google-panel" aria-labelledby="google-title" aria-busy={busy}>
    <h3 id="google-title">{session.role === 'admin' ? 'Google Forms — prova local' : 'Sua conta Google'}</h3>
    {!available && !error && <p>Integração Google não habilitada neste ambiente.</p>}
    {error && <p className="auth-error" role="alert">{error}</p>}
    {message && <p role="status">{message}</p>}
    {session.role === 'aluno' ? <>
      <p>{email ? 'Conta vinculada: ' + email : 'Nenhuma conta Google vinculada.'}</p>
      <p className="report-hint">Vincule a mesma conta que usará para responder. O retorno do Google não confirma envio.</p>
    </> : <p>Autorização da proprietária: {describe(ownerStatus)}.</p>}
    {candidate && <div className="google-candidate">
      {candidate.status === 'candidate' ? <>
        <p>Confira a conta antes de confirmar: <strong>{candidate.email}</strong>.</p>
        <p>{candidate.purpose === 'owner' ? 'Esta conta autorizará a leitura administrativa dos formulários.' : 'Esta conta será vinculada ao aluno desta sessão.'}</p>
        <p>Confirme antes de {new Date(candidate.expiresAt).toLocaleTimeString('pt-BR', { timeZone: 'America/Sao_Paulo' })} (Brasília). Depois desse horário, inicie uma nova autorização.</p>
        <button type="button" disabled={busy} onClick={() => { void action(confirm); }}>Confirmar conta Google</button>
      </> : <p role="status">{candidate.status === 'expired'
        ? 'Esta tentativa expirou. Inicie uma nova autorização Google e confirme a conta assim que retornar.'
        : 'A tentativa não pode ser confirmada. Inicie uma nova autorização.'}</p>}
    </div>}
    {(session.role === 'admin' || !email) && <button type="button" disabled={busy || !available} onClick={() => { void action(start); }}>
      {session.role === 'admin' ? 'Autorizar conta proprietária' : 'Vincular conta Google'}
    </button>}
    <button type="button" disabled={busy} onClick={() => { void action(refresh); }}>Atualizar estado Google</button>
    {session.role === 'admin' && <>
      <form onSubmit={event => { void register(event); }}>
        <h4>{kind === 'proof' ? 'Cadastrar formulário de prova' : 'Cadastrar questionário'}</h4>
        <label htmlFor="google-form-kind">Tipo de questionário</label>
        <select id="google-form-kind" value={kind} disabled={busy} onChange={event => { setKind(event.target.value as typeof kind); setConfirmed(false); }}>
          <option value="proof">Prova de integração</option>
          <option value="initial">Questionário inicial</option>
          <option value="followup">Acompanhamento</option>
          <option value="common">Atividade comum</option>
          <option value="day">Reconexão Day</option>
          <option value="threefm">3FM com Propósito</option>
        </select>
        {kind === 'day' && <>
          <label htmlFor="google-day-date">Data do Day em Brasília</label>
          <input id="google-day-date" type="date" value={dayDate} required disabled={busy}
            onChange={event => { setDayDate(event.target.value); setConfirmed(false); }} />
          <p>Cadastre as cinco perguntas obrigatórias desta data.</p>
        </>}
        {kind === 'common' && <ExerciseLocation value={placement} busy={busy} onSessionExpired={onSessionExpired}
          onChange={value => { setPlacement(value); setConfirmed(false); }} />}
        {kind === 'threefm' && <p>Somente perguntas obrigatórias de escolha única, sem a opção “Outro”. As respostas só são importadas depois que a configuração 3FM for validada e publicada no menu 3FM com Propósito.</p>}
        {kind === 'initial' && <p>O inicial permite a entrada nas demais funcionalidades após uma conclusão válida.</p>}
        {kind === 'followup' && <p>Use uma atividade própria para cada acompanhamento. A liberação ocorre após 30 dias de calendário em Brasília desde o envio válido do inicial.</p>}
        <label htmlFor="google-form-id">ID do formulário na URL de edição</label>
        <input id="google-form-id" ref={formIdInput} value={formId} onChange={event => { setFormId(event.target.value); setConfirmed(false); }} required maxLength={200} disabled={busy} />
        <label htmlFor="google-activity-id">{kind === 'proof' ? 'Identificação da atividade de prova' : 'Identificação da atividade'}</label>
        <input id="google-activity-id" value={activityId} onChange={event => setActivityId(event.target.value)} required maxLength={100} disabled={busy} />
        <label htmlFor="google-form-version">Versão do formulário</label>
        <input id="google-form-version" type="number" min={1} max={2147483647} value={version} onChange={event => setVersion(Number(event.target.value))} required disabled={busy} />
        <label className="google-check"><input type="checkbox" checked={confirmed} onChange={event => setConfirmed(event.target.checked)} disabled={busy} />
          {kind === 'proof'
            ? 'Conferi cinco perguntas obrigatórias, e-mails verificados, edição e resumo desabilitados, limite de uma resposta desabilitado, acesso A/B e ausência de respostas anteriores à prova.'
            : 'Conferi as perguntas obrigatórias, e-mails verificados, edição e resumo desabilitados, acesso dos respondentes e correspondência da atividade e versão.'}
        </label>
        <button type="submit" disabled={busy || !confirmed || ownerStatus !== 'authorized'}>{kind === 'proof' ? 'Cadastrar formulário de prova' : 'Cadastrar questionário'}</button>
      </form>
      <h4>Formulários cadastrados</h4>
      {forms.length === 0 && <p>Nenhum formulário cadastrado.</p>}
      <ul className="report-list">{forms.map(form => <li className="report-entry" key={form.id}>
        <strong>{form.activityId} · versão {form.version}</strong><p>Estado: {describe(form.status)}.</p>
        {form.kind === 'day' && form.dayDate && <p>Data do Day em Brasília: <time dateTime={form.dayDate}>{form.dayDate.split('-').reverse().join('/')}</time></p>}
        {form.lastSyncAt && <p>Última consulta: {new Date(form.lastSyncAt).toLocaleString('pt-BR', { timeZone: 'America/Sao_Paulo' })} (Brasília).</p>}
        {form.lastError === 'methodology_unpublished' ? <p>Aguardando publicação da configuração 3FM; nenhuma resposta foi importada.</p>
          : form.lastError && <p>Consulta pendente de recuperação. Confira a autorização e a configuração.</p>}
        {form.kind === 'common' && form.version < 2147483647 && !forms.some(other => other.activityId === form.activityId && other.version > form.version) &&
          <button type="button" disabled={busy} onClick={() => {
            setKind('common'); setFormId(''); setActivityId(form.activityId); setVersion(form.version + 1);
            setPlacement(form.lessonId ? 'lesson:' + form.lessonId : form.moduleId ? 'module:' + form.moduleId : '');
            setConfirmed(false); formIdInput.current?.focus();
          }}>Preparar nova versão do exercício</button>}
        <button type="button" disabled={busy} onClick={() => { void action(async () => {
          await request(adminRoot + '/catalog/' + form.id + '/sync', {}); await refresh();
          if (alive.current) setMessage('Consulta finalizada. Confira o estado do formulário e as respostas importadas.');
        }); }}>Consultar agora</button>
        <button type="button" disabled={busy} onClick={() => { void action(() => showResponses(form.id)); }}>Ver respostas importadas</button>
      </li>)}</ul>
      {responses && <div aria-labelledby="google-responses-title">
        <h4 id="google-responses-title">Respostas importadas — consulta administrativa</h4>
        {responses.items.length === 0 && <p>Nenhuma resposta importada nesta página.</p>}
        <ul className="report-list">{responses.items.map(item => <li className="report-entry" key={item.id}>
          <p>Associação: {describe(item.state)}.</p>
          {item.author && <p>Aluno: {item.author.email}</p>}
          <time dateTime={item.submittedAt}>{new Date(item.submittedAt).toLocaleString('pt-BR', { timeZone: 'America/Sao_Paulo' })} (Brasília)</time>
          {Object.values(item.response.answers ?? {}).map((answer, index) => <p className="report-text" key={index}>
            Resposta {index + 1}: {(answer.textAnswers?.answers ?? []).map(value => value.value).join(', ')}
          </p>)}
        </li>)}</ul>
        <button type="button" disabled={busy || responses.nextCursor === null || !selected} onClick={() => {
          if (selected && responses.nextCursor !== null) void action(() => showResponses(selected, responses.nextCursor!));
        }}>Próxima página de respostas</button>
        <button type="button" disabled={busy || !selected} onClick={() => { if (selected) void action(() => showResponses(selected)); }}>Primeira página de respostas</button>
      </div>}
      <div className="google-revoke">
        <label className="google-check"><input type="checkbox" checked={revokeConfirmed} onChange={event => setRevokeConfirmed(event.target.checked)} disabled={busy} />
          Entendo que revogar a autorização no Google pode invalidar outros clientes deste mesmo projeto para esta conta.
        </label>
        <button type="button" disabled={busy || !revokeConfirmed || ownerStatus !== 'authorized'} onClick={() => { void action(async () => {
          await request(adminRoot + '/revoke', { confirmProjectRevocation: true });
          if (alive.current) { setRevokeConfirmed(false); setResponses(null); }
          await refresh();
        }); }}>Revogar autorização proprietária</button>
      </div>
    </>}
  </div>;
}
