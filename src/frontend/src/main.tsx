import { useEffect, useState } from 'react';
import { createRoot } from 'react-dom/client';
import '@fontsource/dm-sans/400.css';
import '@fontsource/dm-sans/500.css';
import '@fontsource/dm-sans/600.css';
import '@fontsource/dm-sans/700.css';
import '@fontsource/dm-sans/800.css';
import './prototype.css';
import './style.css';
import { AuthPanel } from './AuthPanel';

type Connection = 'loading' | 'ready' | 'error';

function ConnectionStatus() {
  const [connection, setConnection] = useState<Connection>('loading');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    let active = true;
    const timeout = setTimeout(() => controller.abort(), 8000);
    setConnection('loading');
    async function connect() {
      try {
        const response = await fetch('/api/foundation', { signal: controller.signal });
        if (!response.ok) throw new Error('unavailable');
        const data: unknown = await response.json();
        if (typeof data !== 'object' || data === null || !('status' in data) || data.status !== 'ready')
          throw new Error('invalid response');
        if (active) setConnection('ready');
      } catch {
        if (active) setConnection('error');
      } finally {
        clearTimeout(timeout);
      }
    }
    void connect();
    return () => { active = false; clearTimeout(timeout); controller.abort(); };
  }, [attempt]);

  return <div className="connection" aria-live="polite" aria-busy={connection === 'loading'}>
    <span className={`dot ${connection}`} aria-hidden="true" />
    <p>{connection === 'loading' ? 'Conectando…' : connection === 'ready'
      ? 'Conexão estabelecida.' : 'Não foi possível conectar. Tente novamente em instantes.'}</p>
    <button type="button" className="btn-link" disabled={connection === 'loading'} onClick={() => setAttempt(value => value + 1)}>
      {connection === 'loading' ? 'Aguarde…' : 'Verificar conexão'}
    </button>
  </div>;
}

createRoot(document.getElementById('root')!).render(<AuthPanel connection={<ConnectionStatus />} />);
