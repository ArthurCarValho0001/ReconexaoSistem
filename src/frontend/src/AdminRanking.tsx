import { useEffect, useState } from 'react';
import { getJson, integer, withTimeout } from './api';

type Row = { studentId: string; email: string | null; balance: number };

function isRanking(value: unknown): value is { items: Row[] } {
  if (!value || typeof value !== 'object' || !('items' in value) || !Array.isArray(value.items) || value.items.length > 100) return false;
  return value.items.every(item => item && typeof item === 'object' && typeof item.studentId === 'string' &&
    (typeof item.email === 'string' || item.email === null) && integer(item.balance) && item.balance >= 0);
}

export function AdminRanking({ onSessionExpired }: { onSessionExpired: () => void }) {
  const [rows, setRows] = useState<Row[]>([]);
  const [state, setState] = useState<'loading' | 'error' | 'forbidden' | 'ready'>('loading');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    const request = withTimeout();
    setState('loading');
    async function load() {
      try {
        const response = await getJson('/api/admin/ranking', request.signal);
        if (!active) return;
        if (response.status === 401) { onSessionExpired(); return; }
        if (response.status === 403) { setState('forbidden'); return; }
        if (!response.ok) throw new Error('unavailable');
        const data: unknown = await response.json();
        if (!active) return;
        if (!isRanking(data)) throw new Error('invalid');
        setRows(data.items); setState('ready');
      } catch { if (active) setState('error'); }
      finally { request.done(); }
    }
    void load();
    return () => { active = false; request.cancel(); };
  }, [attempt, onSessionExpired]);

  const tied = (balance: number) => rows.filter(row => row.balance === balance).length > 1;
  // Mesma posição para saldos iguais: nenhuma ordem oficial é atribuída entre empatados.
  const position = (balance: number) => rows.filter(row => row.balance > balance).length + 1;

  return <>
    <div className="alert">Somente pontos de participação registrados pela plataforma. Visível apenas para administradores;
      período e critério de desempate ainda não foram definidos.</div>
    <div className="panel tight" aria-busy={state === 'loading'}>
      {state === 'loading' ? <p className="empty" role="status">Consultando ranking…</p>
        : state === 'forbidden' ? <p className="empty" role="alert">Sua conta não tem permissão para consultar o ranking.</p>
        : state === 'error' ? <div className="empty" role="alert"><p>Não foi possível consultar o ranking.</p>
          <button type="button" className="btn btn-light btn-sm" onClick={() => setAttempt(value => value + 1)}>Tentar novamente</button></div>
        : rows.length === 0 ? <p className="empty">Nenhum aluno cadastrado.</p>
        : <div className="table-wrap"><table className="data-table">
          <thead><tr><th scope="col">Posição</th><th scope="col">Aluno</th><th scope="col">Pontos</th><th scope="col">Empate</th></tr></thead>
          <tbody>{rows.map(row => <tr key={row.studentId}>
            <td>{position(row.balance)}º</td>
            <td><strong>{row.email ?? 'Conta sem e-mail'}</strong></td>
            <td>{row.balance}</td>
            <td>{tied(row.balance) ? <span className="tag amber">Empate — sem critério definido</span> : '—'}</td>
          </tr>)}</tbody>
        </table></div>}
    </div>
    <p className="caption">Saldos iguais ocupam a mesma posição; a ordem entre eles é apenas alfabética para exibição.</p>
  </>;
}
