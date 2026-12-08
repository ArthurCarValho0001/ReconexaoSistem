import { useEffect, useRef, useState, type FormEvent } from 'react';
import { getJson, withTimeout } from './api';

export function PrivateFileUpload({ id, kind, onSessionExpired }: { id: string; kind: 'PDF' | 'MP4'; onSessionExpired: () => void }) {
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState('');
  const active = useRef<AbortController | null>(null);
  useEffect(() => () => active.current?.abort(), []);
  async function upload(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const file = new FormData(form).get('file');
    if (active.current || !(file instanceof File)) return;
    if (!file.size) { setMessage('Selecione um arquivo com conteúdo.'); return; }
    const controller = new AbortController();
    active.current = controller;
    setBusy(true); setMessage('');
    const request = withTimeout();
    try {
      const tokenResponse = await getJson('/api/auth/csrf', AbortSignal.any([request.signal, controller.signal]));
      request.done();
      if (tokenResponse.status === 401) { onSessionExpired(); return; }
      if (!tokenResponse.ok) throw new Error();
      const { token } = await tokenResponse.json();
      const path = kind === 'PDF' ? `/api/admin/catalog/materials/${id}/file` : `/api/admin/videos/${id}/file`;
      const response = await fetch(path, { method: 'POST', credentials: 'same-origin',
        headers: { 'Content-Type': kind === 'PDF' ? 'application/pdf' : 'video/mp4', 'X-CSRF-TOKEN': token }, body: file, signal: controller.signal });
      if (response.status === 401) { onSessionExpired(); return; }
      if (!response.ok) {
        setMessage(response.status === 413 ? 'O arquivo excede o limite do servidor.' : response.status === 409
          ? (kind === 'PDF' ? 'O material deve estar em rascunho para receber um arquivo.' : 'Já existe um MP4 vinculado a este registro.') : 'Confira o arquivo e a disponibilidade do armazenamento.');
        return;
      }
      form.reset(); setMessage(kind === 'PDF' ? 'PDF salvo. O material está pronto para publicação.' : 'MP4 salvo no armazenamento privado.');
    } catch { setMessage(controller.signal.aborted ? 'Envio interrompido. A gravação do arquivo não foi confirmada.' : 'Não foi possível confirmar o envio do arquivo.'); }
    finally { request.done(); active.current = null; setBusy(false); }
  }
  return <form className="learning-form" onSubmit={upload}><label>Arquivo {kind}
    <input type="file" name="file" accept={kind === 'PDF' ? 'application/pdf,.pdf' : 'video/mp4,.mp4'} required disabled={busy} /></label>
    <button type="submit" disabled={busy}>Enviar {kind}</button>
    {busy && <button type="button" onClick={() => active.current?.abort()}>Cancelar envio</button>}
    {message && <p role="status">{message}</p>}
  </form>;
}
