import { useEffect, useRef, useState, type FormEvent } from 'react';
import { getJson, withTimeout } from './api';
import { learningError, mutateLearning } from './learningApi';

export function PurchaseActivationPanel() {
  const [code] = useState(() => window.location.hash.slice('#ativar='.length));
  const [busy, setBusy] = useState(false);
  const [activated, setActivated] = useState(false);
  const [message, setMessage] = useState('');
  const password = useRef<HTMLInputElement>(null);
  useEffect(() => {
    window.history.replaceState(null, '', window.location.pathname + window.location.search);
  }, []);

  async function activate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !password.current) return;
    const value = password.current.value;
    setBusy(true); setMessage('');
    const request = withTimeout();
    try {
      const csrf = await getJson('/api/auth/csrf', request.signal);
      if (!csrf.ok) throw new Error('csrf');
      const { token } = await csrf.json() as { token: string };
      const response = await fetch('/api/auth/activate', {
        method: 'POST', credentials: 'same-origin', signal: request.signal,
        headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
        body: JSON.stringify({ code, password: value }),
      });
      if (response.ok) { password.current.value = ''; setActivated(true); return; }
      const result = await response.json().catch(() => ({})) as { status?: string };
      const messages: Record<string, string> = {
        sign_out_before_activation: 'Saia da conta conectada e reabra o convite pelo e-mail.',
        invalid_activation: 'Convite inválido, expirado ou já utilizado. Entre na plataforma ou peça a reemissão à administração.',
        contact_admin: 'Procure a administração para regularizar a ativação desta compra.',
        password_requirements: 'Use pelo menos 12 caracteres, com maiúscula, minúscula, número e símbolo.',
        grant_calendar_pending: 'A data final deste acesso precisa de confirmação da administração.',
      };
      setMessage(messages[result.status ?? ''] ?? (response.status === 429 ? 'Aguarde um minuto e tente novamente.' : 'Não foi possível ativar agora. Tente novamente.'));
    } catch { setMessage('Não foi possível confirmar a ativação. Tente entrar ou abra novamente o convite recebido.'); }
    finally { request.done(); setBusy(false); }
  }
  return <section className="auth-panel">
    <h2>Ativar conta</h2>
    {activated ? <p role="status">Conta ativada. Entre usando o e-mail da compra e a senha criada.</p> :
      <form onSubmit={activate}>
        <label htmlFor="activation-password">Crie sua senha</label>
        <input id="activation-password" type="password" ref={password} minLength={12} maxLength={256}
          autoComplete="new-password" required disabled={busy} aria-describedby="activation-requirements" />
        <p id="activation-requirements">Use pelo menos 12 caracteres, com maiúscula, minúscula, número e símbolo.</p>
        <button type="submit" disabled={busy}>Ativar conta</button>
      </form>}
    {message && <p role="alert">{message}</p>}
    <a href="/">Ir para o login</a>
  </section>;
}

export function PurchaseActivationReissue({ orderId, onSessionExpired }: { orderId: string; onSessionExpired: () => void }) {
  const [busy, setBusy] = useState(false);
  const [queued, setQueued] = useState(false);
  const [message, setMessage] = useState('');
  const requestId = useRef<string | null>(null);
  async function reissue() {
    if (busy || queued) return;
    setBusy(true); setMessage('');
    requestId.current ??= crypto.randomUUID();
    try {
      await mutateLearning('/api/admin/payments/' + encodeURIComponent(orderId) + '/invitation', { requestId: requestId.current });
      setQueued(true);
    } catch (error) { setMessage(learningError(error, onSessionExpired)); }
    finally { setBusy(false); }
  }
  return <div>
    <button type="button" disabled={busy || queued} onClick={reissue}>Reemitir convite de ativação</button>
    {queued && <p role="status">Novo convite na fila de envio.</p>}
    {message && <p role="alert">{message}</p>}
  </div>;
}
