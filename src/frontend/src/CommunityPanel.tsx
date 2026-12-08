import { useState, type FormEvent } from 'react';
import { learningError, LoadMessage, mutateLearning, useLearning } from './learningApi';

type Props = { onSessionExpired: () => void };
type Settings = { inviteUrl: string | null };

export function CommunityPanel({ admin, onSessionExpired }: Props & { admin: boolean }) {
  return admin ? <SettingsPanel onSessionExpired={onSessionExpired} /> : <StudentPanel onSessionExpired={onSessionExpired} />;
}

function SettingsPanel({ onSessionExpired }: Props) {
  const { data, error, reload } = useLearning<Settings>('/api/admin/community', onSessionExpired);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [failure, setFailure] = useState('');
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const inviteUrl = new FormData(event.currentTarget).get('inviteUrl');
    setBusy(true); setFailure(''); setNotice('');
    try {
      await mutateLearning('/api/admin/community', { inviteUrl });
      setNotice(inviteUrl ? 'Convite atualizado.' : 'Convite removido da plataforma.');
      reload();
    } catch (reason) { setFailure(learningError(reason, onSessionExpired)); }
    finally { setBusy(false); }
  }
  if (!data) return <LoadMessage error={error} reload={reload} />;
  return <section className="panel">
    <form className="learning-form" onSubmit={submit} key={data.inviteUrl}>
      <label>Convite do grupo no WhatsApp<input type="url" name="inviteUrl" maxLength={512} defaultValue={data.inviteUrl ?? ''} /></label>
      <p>Use o link de convite de chat.whatsapp.com. Deixe em branco para remover o link da plataforma.</p>
      <button type="submit" disabled={busy}>Salvar convite</button>
    </form>
    {notice && <p role="status">{notice}</p>}
    {failure && <p role="alert">{failure}</p>}
  </section>;
}

function StudentPanel({ onSessionExpired }: Props) {
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  async function open() {
    if (busy) return;
    setBusy(true); setNotice('');
    try {
      const settings = await mutateLearning<Settings>('/api/student/community/open', {});
      if (!settings.inviteUrl) setNotice('O convite ainda não está disponível.');
      else if (/^https:\/\/chat\.whatsapp\.com\/[a-zA-Z0-9_-]+$/.test(settings.inviteUrl)) window.location.assign(settings.inviteUrl);
      else setNotice('O convite precisa ser atualizado pela administração.');
    } catch (reason) { setNotice(learningError(reason, onSessionExpired)); }
    finally { setBusy(false); }
  }
  return <section className="panel">
    <button type="button" disabled={busy} onClick={open}>Abrir grupo no WhatsApp</button>
    {notice && <p role="status">{notice}</p>}
  </section>;
}
