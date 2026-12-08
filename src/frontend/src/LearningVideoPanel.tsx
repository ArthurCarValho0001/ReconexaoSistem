import { useEffect, useRef, useState, type FormEvent } from 'react';
import { PrivateFileUpload } from './PrivateFileUpload';
import { LearningError, learningError, LoadMessage, mutateLearning, useLearning } from './learningApi';

type Progress = { durationMs: number; watchedMs: number; completed: boolean };
type Props = { onSessionExpired: () => void };

export type RecordingWindow = { id: string; meetingId: string; availableFrom: string | null; availableUntil: string | null };

export function RecordingAvailability({ video, onSaved, onSessionExpired }: Props & { video: RecordingWindow; onSaved: () => void }) {
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);
  function local(value: string | null) {
    if (!value) return '';
    const instant = new Date(value);
    return new Date(instant.getTime() - instant.getTimezoneOffset() * 60000).toISOString().slice(0, 23);
  }
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const fields = new FormData(event.currentTarget);
    const instant = (name: string) => fields.get(name) ? new Date(String(fields.get(name))).toISOString() : null;
    setBusy(true); setError('');
    try {
      const availableFrom = instant('from'), availableUntil = instant('until');
      if (availableFrom && availableUntil && availableFrom >= availableUntil) {
        setError('O fim deve ser posterior ao início.'); return;
      }
      await mutateLearning('/api/admin/videos/' + video.id + '/availability', { availableFrom, availableUntil });
      setOpen(false); setSaved(true); onSaved();
    } catch (reason) { setError(learningError(reason, onSessionExpired)); }
    finally { setBusy(false); }
  }
  return <div><p>ID do MP4 local {video.id}</p>
    <PrivateFileUpload id={video.id} kind="MP4" onSessionExpired={onSessionExpired} />
    {open ? <form className="learning-form" onSubmit={submit}>
      <p>Horários no fuso do dispositivo. Um campo vazio deixa essa extremidade da janela em aberto.</p>
      <label>Início da exibição<input name="from" type="datetime-local" step="0.001" defaultValue={local(video.availableFrom)} /></label>
      <label>Fim da exibição<input name="until" type="datetime-local" step="0.001" defaultValue={local(video.availableUntil)} /></label>
      {error && <p role="alert">{error}</p>}
      <button disabled={busy}>Salvar disponibilidade</button>
      <button type="button" disabled={busy} onClick={() => setOpen(false)}>Cancelar</button>
    </form> : <button type="button" onClick={() => { setOpen(true); setSaved(false); setError(''); }}>Editar disponibilidade da gravação</button>}
    {saved && <p role="status">Disponibilidade atualizada.</p>}
  </div>;
}

export function LearningVideoDisclosure({ id, label, onSessionExpired }: Props & { id: string; label: string }) {
  const [open, setOpen] = useState(false);
  return <>
    <button type="button" aria-expanded={open} onClick={() => setOpen(value => !value)}>{open ? 'Fechar vídeo' : label}</button>
    {open && <LearningVideoPlayer key={id} id={id} onSessionExpired={onSessionExpired} />}
  </>;
}

function LearningVideoPlayer({ id, onSessionExpired }: Props & { id: string }) {
  const { data, error, reload } = useLearning<Progress>(`/api/student/videos/${id}`, onSessionExpired);
  const [progress, setProgress] = useState<Progress>();
  const [failure, setFailure] = useState('');
  const video = useRef<HTMLVideoElement>(null);
  const playback = useRef<{ id: string; sequence: number } | undefined>(undefined);
  const queue = useRef<Promise<void>>(Promise.resolve());
  const alive = useRef(true);
  const lastSample = useRef(0);
  const seeking = useRef(false);

  useEffect(() => {
    alive.current = true;
    return () => { alive.current = false; };
  }, []);

  function sample(discontinuity: boolean) {
    const player = video.current;
    if (!player || !data) return;
    const captured = {
      positionMs: Math.min(data.durationMs, Math.round(player.currentTime * 1000)),
      playing: !player.paused && !player.ended && player.playbackRate === 1 && !player.seeking,
      discontinuity: discontinuity || seeking.current || player.playbackRate !== 1,
    };
    lastSample.current = performance.now();
    queue.current = queue.current.then(async () => {
      if (!alive.current) return;
      try {
        if (!playback.current) {
          if (!captured.playing) return;
          const result = await mutateLearning<{ playbackId: string }>(`/api/student/videos/${id}/playback`, {});
          playback.current = { id: result.playbackId, sequence: 0 };
        }
        if (!alive.current) return;
        const result = await mutateLearning<Progress>(`/api/student/videos/${id}/observe`, {
          playbackId: playback.current.id, sequence: ++playback.current.sequence, ...captured,
        });
        if (alive.current) { setProgress(result); setFailure(''); }
      } catch (reason) {
        playback.current = undefined;
        if (alive.current) {
          if (reason instanceof LearningError && reason.status === 409) video.current?.pause();
          setFailure(learningError(reason, onSessionExpired));
        }
      }
    });
  }

  if (!data) return <LoadMessage error={error} reload={reload} />;
  const display = progress ?? data;
  return <div className="video-panel">
    <video ref={video} controls preload="metadata" src={`/api/student/videos/${id}/media`}
      aria-label="Vídeo da atividade" onPlay={() => sample(true)} onPause={() => sample(false)}
      onEnded={() => sample(false)} onSeeking={() => { seeking.current = true; }}
      onSeeked={() => { seeking.current = false; sample(true); }} onRateChange={() => sample(true)}
      onWaiting={() => sample(true)} onPlaying={() => sample(true)}
      onTimeUpdate={() => { if (video.current && !video.current.paused && performance.now() - lastSample.current >= 4500) sample(false); }}
      onError={() => setFailure('O arquivo do vídeo não pôde ser reproduzido.')} />
    <p>{Math.floor(display.watchedMs * 100 / display.durationMs)}% de trechos registrados{display.completed ? ' · Concluído' : ''}</p>
    {failure && <p role="alert">{failure}</p>}
  </div>;
}

export function LocalVideoRegistration({ lessonId, meetingId, onSaved, onSessionExpired }: Props & {
  lessonId?: string; meetingId?: string; onSaved: () => void;
}) {
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const values = new FormData(event.currentTarget);
    const date = (field: string) => values.get(field) ? new Date(String(values.get(field))).toISOString() : null;
    setBusy(true); setError('');
    try {
      await mutateLearning('/api/admin/videos', {
        lessonId, meetingId, durationMs: Math.round(Number(values.get('duration')) * 1000),
        availableFrom: date('from'), availableUntil: date('until'),
      });
      setOpen(false); onSaved();
    } catch (reason) { setError(learningError(reason, onSessionExpired)); }
    finally { setBusy(false); }
  }
  return open ? <form className="learning-form" onSubmit={event => void submit(event)}>
    <label>Duração do MP4 em segundos<input name="duration" type="number" min="1" step="0.001" required /></label>
    <label>Disponível a partir de<input name="from" type="datetime-local" /></label>
    <label>Disponível até<input name="until" type="datetime-local" /></label>
    {error && <p role="alert">{error}</p>}
    <div className="learning-actions">
      <button type="submit" disabled={busy}>Cadastrar vídeo</button>
      <button type="button" disabled={busy} onClick={() => setOpen(false)}>Cancelar</button>
    </div>
  </form> : <button type="button" onClick={() => setOpen(true)}>Vincular vídeo local</button>;
}
