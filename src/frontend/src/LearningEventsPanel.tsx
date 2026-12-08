import { useState, type FormEvent } from 'react';
import { formatBrasilia, learningError, LoadMessage, mutateLearning, useLearning } from './learningApi';
import { LearningVideoDisclosure, LocalVideoRegistration, RecordingAvailability, type RecordingWindow } from './LearningVideoPanel';

type Meeting = {
  id: string; title: string; description: string; startsAt: string; opensAt: string; closesAt: string;
  cancelled: boolean; mediation: boolean; canJoin?: boolean; published?: boolean; joinUrl?: string; classId?: string | null;
  videoId?: string | null;
};
type Notice = { id: string; title: string; text: string; createdAt: string; published?: boolean; meetingId?: string | null };
type Events = { meetings: Meeting[]; notices: Notice[]; classes?: { id: string; name: string }[];
  videos?: RecordingWindow[]; localVideoEnabled?: boolean };
type Editing = { kind: 'meeting'; item?: Meeting } | { kind: 'notice'; item?: Notice };
type Props = { admin: boolean; onSessionExpired: () => void };

function localInput(value?: string) {
  if (!value) return '';
  const date = new Date(value);
  return new Date(date.valueOf() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
}

function meetingUrl(value: string) {
  const url = new URL(value);
  if (url.protocol !== 'https:' || url.port || url.username || url.password ||
    (url.hostname !== 'meet.google.com' && url.hostname !== 'zoom.us' && !url.hostname.endsWith('.zoom.us'))) return null;
  return url.href;
}

export function LearningEventsPanel({ admin, onSessionExpired }: Props) {
  const { data, error, reload } = useLearning<Events>(admin ? '/api/admin/events' : '/api/student/events', onSessionExpired);
  const [editing, setEditing] = useState<Editing>();
  const [feedback, setFeedback] = useState({ message: '', error: '' });
  const [busy, setBusy] = useState(false);
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!editing || busy) return;
    const fields = new FormData(event.currentTarget);
    const common = { id: editing.item?.id, title: fields.get('title'), published: fields.has('published') };
    setBusy(true); setFeedback({ message: '', error: '' });
    try {
      if (editing.kind === 'meeting') {
        const utc = (name: string) => new Date(String(fields.get(name))).toISOString();
        await mutateLearning('/api/admin/events/meetings', {
          ...common, description: fields.get('description'), joinUrl: fields.get('url'), startsAt: utc('startsAt'),
          opensAt: utc('opensAt'), closesAt: utc('closesAt'), cancelled: fields.has('cancelled'),
          mediation: fields.has('mediation'), classId: fields.get('classId') || null,
        });
      } else await mutateLearning('/api/admin/events/notices', { ...common, text: fields.get('text') });
      reload(); setEditing(undefined); setFeedback({ message: 'Registro salvo.', error: '' });
    } catch (reason) { setFeedback({ message: '', error: learningError(reason, onSessionExpired) }); }
    finally { setBusy(false); }
  }
  async function join(id: string) {
    if (busy) return;
    setBusy(true); setFeedback({ message: '', error: '' });
    try {
      const { joinUrl } = await mutateLearning<{ joinUrl: string }>(`/api/student/events/meetings/${id}/join`, {});
      const url = meetingUrl(joinUrl);
      if (!url) throw new Error('invalid meeting URL');
      window.location.assign(url);
    } catch (reason) { setFeedback({ message: '', error: learningError(reason, onSessionExpired) }); reload(); }
    finally { setBusy(false); }
  }
  if (!data) return <LoadMessage error={error} reload={reload} />;
  return <>
    {admin && <div className="learning-actions">
      <button type="button" onClick={() => setEditing({ kind: 'meeting' })}>Nova reunião</button>
      <button type="button" onClick={() => setEditing({ kind: 'notice' })}>Novo aviso</button>
    </div>}
    {feedback.message && <p role="status">{feedback.message}</p>}
    {feedback.error && <p role="alert">{feedback.error}</p>}
    {editing && <section className="panel learning-item">
      <h2>{editing.kind === 'meeting' ? 'Dados da reunião' : 'Dados do aviso'}</h2>
      <form className="learning-form" key={editing.kind + (editing.item?.id ?? '')} onSubmit={event => void submit(event)}>
        <label>Título<input name="title" defaultValue={editing.item?.title} maxLength={editing.kind === 'meeting' ? 180 : 220} required /></label>
        {editing.kind === 'meeting' ? <>
          <label>Descrição<textarea name="description" defaultValue={editing.item?.description} maxLength={4000} /></label>
          <label>Link do Meet ou Zoom<input name="url" type="url" defaultValue={editing.item?.joinUrl} maxLength={2048} required /></label>
          <label>Turma<select name="classId" defaultValue={editing.item?.classId ?? ''}>
            <option value="">Todas as turmas</option>
            {data.classes?.map(item => <option key={item.id} value={item.id}>{item.name}</option>)}
          </select></label>
          <p>Informe datas e horários no fuso do dispositivo.</p>
          <label>Início<input name="startsAt" type="datetime-local" defaultValue={localInput(editing.item?.startsAt)} required /></label>
          <label>Abertura do link<input name="opensAt" type="datetime-local" defaultValue={localInput(editing.item?.opensAt)} required /></label>
          <label>Encerramento do link<input name="closesAt" type="datetime-local" defaultValue={localInput(editing.item?.closesAt)} required /></label>
          <label><input name="cancelled" type="checkbox" defaultChecked={editing.item?.cancelled} /> Cancelada</label>
          <label><input name="mediation" type="checkbox" defaultChecked={editing.item?.mediation} /> Mediação de Conflito</label>
        </> : <label>Mensagem<textarea name="text" defaultValue={editing.item?.text} maxLength={4000} required /></label>}
        <label><input name="published" type="checkbox" defaultChecked={editing.item?.published} /> Publicado</label>
        <div className="learning-actions">
          <button type="submit" disabled={busy}>Salvar</button>
          <button type="button" disabled={busy} onClick={() => setEditing(undefined)}>Cancelar edição</button>
        </div>
      </form>
    </section>}
    <div className="events-grid">
      <section aria-label="Reuniões">
        <h2>Reuniões</h2>
        {!data.meetings.length && <p>Nenhuma reunião disponível.</p>}
        {data.meetings.map(item => <article className="panel learning-item" key={item.id}>
          {item.mediation && <p className="eyebrow">Mediação de Conflito</p>}
          <h3>{item.title}</h3>
          <p>{formatBrasilia(item.startsAt)} (Brasília){item.cancelled && ' · Cancelada'}</p>
          <p className="learning-text">{item.description}</p>
          {admin ? <>
            <p>{item.published ? 'Publicada' : 'Rascunho'} · {data.classes?.find(row => row.id === item.classId)?.name ?? 'Todas as turmas'}</p>
            <button type="button" onClick={() => setEditing({ kind: 'meeting', item })}>Editar reunião</button>
            {data.localVideoEnabled && <div className="learning-actions">
              {data.videos?.some(video => video.meetingId === item.id)
                ? <RecordingAvailability video={data.videos.find(video => video.meetingId === item.id)!} onSaved={reload} onSessionExpired={onSessionExpired} />
                : <LocalVideoRegistration meetingId={item.id} onSaved={reload} onSessionExpired={onSessionExpired} />}
            </div>}
          </> : item.canJoin ? <button type="button" disabled={busy} onClick={() => void join(item.id)}>Abrir reunião</button>
            : !item.cancelled && <p>O link abre em {formatBrasilia(item.opensAt)} e fecha em {formatBrasilia(item.closesAt)} (Brasília).</p>}
          {!admin && item.videoId && <LearningVideoDisclosure id={item.videoId} label="Assistir à gravação" onSessionExpired={onSessionExpired} />}
        </article>)}
      </section>
      <section aria-label="Avisos">
        <h2>Avisos</h2>
        {!data.notices.length && <p>Nenhum aviso disponível.</p>}
        {data.notices.map(item => <article className="panel learning-item" key={item.id}>
          <h3>{item.title}</h3>
          <p>{formatBrasilia(item.createdAt)} (Brasília)</p>
          <p className="learning-text">{item.text}</p>
          {admin && !item.meetingId && <button type="button" onClick={() => setEditing({ kind: 'notice', item })}>Editar aviso</button>}
        </article>)}
      </section>
    </div>
  </>;
}
