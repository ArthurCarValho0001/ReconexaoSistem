import { NotificationPanel } from './NotificationPanel';
import { PurchaseActivationReissue } from './PurchaseActivationPanel';
import { useState, type FormEvent } from 'react';
import { formatBrasilia, learningError, LoadMessage, mutateLearning, readLearning, useLearning } from './learningApi';
import { withTimeout } from './api';

type Props = { onSessionExpired: () => void };
type RoleProps = Props & { admin: boolean };
type Grant = { id: string; reason: string; startsAt: string; endsAt: string; revokedAt: string | null };
type Access = { activeUntil: string | null; latestEnd: string | null; initialCompleted: boolean; highestLevel: number;
  warning: 'expired' | 'expires_soon' | null; renewalPriceCents: number | null; renewalOfferId?: string | null };
const currency = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
function formatPrice(cents: number) {
  const fraction = Math.abs(cents % 100).toString().padStart(2, '0');
  const reais = Math.sign(cents) * ((Math.abs(cents) - Math.abs(cents % 100)) / 100);
  return currency.formatToParts(reais).map(part => part.type === 'fraction' ? fraction : part.value).join('');
}

export function AccessPanel({ admin, onSessionExpired, initialEmail = '' }: RoleProps & { initialEmail?: string }) {
  return admin ? <><AdminAccess initialEmail={initialEmail} onSessionExpired={onSessionExpired} /><RenewalPricePanel onSessionExpired={onSessionExpired} />
    <ExpirationPanel onSessionExpired={onSessionExpired} /><PaymentHistoryPanel onSessionExpired={onSessionExpired} /><NotificationPanel onSessionExpired={onSessionExpired} /></>
    : <StudentAccess onSessionExpired={onSessionExpired} />;
}

function ExpirationPanel({ onSessionExpired }: Props) {
  const [page, setPage] = useState(1);
  const { data, error, reload } = useLearning<{
    items: { email: string; endsAt: string; expired: boolean }[]; hasMore: boolean;
  }>(`/api/admin/learning/access/expirations?page=${page}`, onSessionExpired);
  return <section className="panel">
    <h2>Acessos vencidos ou a vencer em até 60 dias</h2>
    {!data ? <LoadMessage error={error} reload={reload} /> : <>
      {data.items.length === 0 && <p>Nenhuma vigência nesta página.</p>}
      <ul className="learning-list">{data.items.map(item => <li key={item.email}>
        <strong>{item.email}</strong> · {item.expired ? 'Venceu' : 'Vence'} em {formatBrasilia(item.endsAt)} (Brasília)
      </li>)}</ul>
      <div className="learning-actions">
        {page > 1 && <button onClick={() => setPage(page - 1)}>Página anterior</button>}
        {data.hasMore && <button onClick={() => setPage(page + 1)}>Próxima página</button>}
      </div>
    </>}
  </section>;
}

export function HomeAccessWarning({ onSessionExpired, onAccess }: Props & { onAccess: () => void }) {
  const { data } = useLearning<Access>('/api/student/learning/access', onSessionExpired);
  if (!data?.warning || !data.latestEnd) return null;
  return <section className="panel">
    <h2>{data.warning === 'expired' ? 'Seu acesso venceu' : 'Seu acesso está perto do vencimento'}</h2>
    <p>Vencimento em {formatBrasilia(data.latestEnd)} (Brasília).</p>
    <button type="button" onClick={onAccess}>Consultar renovação</button>
  </section>;
}

function StudentAccess({ onSessionExpired }: Props) {
  const { data, error, reload } = useLearning<Access>('/api/student/learning/access', onSessionExpired);
  if (!data) return <LoadMessage error={error} reload={reload} />;
  return <section className="panel">
    <h2>Vigência</h2>
    {data.activeUntil ? <p>Acesso ativo até {formatBrasilia(data.activeUntil)} (Brasília).</p>
      : <p>Acesso comercial indisponível. Procure a administração para regularizar ou renovar.</p>}
    {data.warning === 'expires_soon' && <p role="status">Seu acesso vence em até 60 dias.</p>}
    {data.warning === 'expired' && data.latestEnd && <p>Vencido em {formatBrasilia(data.latestEnd)} (Brasília).</p>}
    {data.renewalPriceCents != null && <p>Valor atual da renovação: {formatPrice(data.renewalPriceCents)}.</p>}
    {data.renewalOfferId && <p>Oferta {data.renewalOfferId} · Renovação por mais dois anos, sem cobrança automática.</p>}
    {data.activeUntil && !data.initialCompleted && <p>Conclua o questionário inicial na Visão geral para acessar os conteúdos.</p>}
    {data.highestLevel > 0 && <p>{data.highestLevel === 2 ? 'Reconexão I e II liberados.' : 'Reconexão I liberado.'}</p>}
  </section>;
}

function RenewalPricePanel({ onSessionExpired }: Props) {
  const { data, error, reload } = useLearning<{ cents: number | null }>('/api/admin/renewal-price', onSessionExpired);
  const [input, setInput] = useState('');
  const [busy, setBusy] = useState(false);
  const [feedback, setFeedback] = useState({ message: '', error: '' });
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    // Aceita 1234,56, 1234.56 e o agrupamento brasileiro 1.234,56; 1.234 sem vírgula segue ambíguo e é recusado.
    const trimmed = input.trim();
    const value = (/^\d{1,3}(\.\d{3})+,\d{1,2}$/.test(trimmed) ? trimmed.replaceAll('.', '') : trimmed).replace(',', '.');
    const [reais, fraction = ''] = value.split('.');
    const cents = /^\d+(\.\d{1,2})?$/.test(value) ? Number(reais + fraction.padEnd(2, '0')) : 0;
    if (!Number.isSafeInteger(cents) || cents <= 0) {
      setFeedback({ message: '', error: 'Informe um valor positivo com até duas casas decimais, por exemplo 1.234,56.' }); return;
    }
    setBusy(true); setFeedback({ message: '', error: '' });
    try {
      await mutateLearning('/api/admin/renewal-price', { cents });
      setFeedback({ message: 'Preço de renovação salvo.', error: '' }); setInput(''); reload();
    } catch (reason) { setFeedback({ message: '', error: learningError(reason, onSessionExpired) }); }
    finally { setBusy(false); }
  }
  return <section className="panel learning-item">
    <h2>Preço de renovação</h2>
    {!data ? <LoadMessage error={error} reload={reload} /> : <>
      <p>{data.cents == null ? 'Nenhum preço configurado.' : `Valor atual: ${formatPrice(data.cents)}.`}</p>
      <form className="learning-form" onSubmit={event => void submit(event)}>
        <label>Novo valor em reais<input inputMode="decimal" disabled={busy} value={input} onChange={event => setInput(event.target.value)} required /></label>
        <button type="submit" disabled={busy}>Salvar preço</button>
      </form>
      {feedback.message && <p role="status">{feedback.message}</p>}
      {feedback.error && <p role="alert">{feedback.error}</p>}
    </>}
  </section>;
}

type Purchase = { id: string; canReissue: boolean; requiresAccountReview: boolean; kind: 'initial' | 'renewal'; status: string; amountCents: number; createdAt: string };
const paymentStatus: Record<string, string> = {
  pending: 'Pendente', confirmed: 'Confirmado', refunded: 'Estornado', chargeback: 'Chargeback',
};

function PaymentHistoryPanel({ onSessionExpired }: Props) {
  const [orders, setOrders] = useState<Purchase[]>();
  const [email, setEmail] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  async function search(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const request = withTimeout();
    setBusy(true); setError(''); setOrders(undefined);
    try { setOrders(await readLearning<Purchase[]>('/api/admin/payments?email=' + encodeURIComponent(email), request.signal)); }
    catch (reason) { setError(learningError(reason, onSessionExpired)); }
    finally { request.done(); setBusy(false); }
  }
  return <section className="panel learning-item">
    <h2>Histórico de pagamentos</h2>
    <form className="learning-form" onSubmit={event => void search(event)}>
      <label>E-mail do comprador<input type="email" value={email} required maxLength={254} disabled={busy}
        onChange={event => { setEmail(event.target.value); setOrders(undefined); setError(''); }} /></label>
      <button type="submit" disabled={busy}>Consultar pagamentos</button>
    </form>
    {error && <p role="alert">{error}</p>}
    {orders?.length === 0 && <p>Nenhum pedido registrado para este e-mail.</p>}
    {!!orders?.length && <ul className="learning-list">{orders.map(order => <li key={order.id}>
      {order.kind === 'renewal' ? 'Renovação' : 'Compra inicial'} · {formatPrice(order.amountCents)} · {paymentStatus[order.status] ?? order.status}
      <div>{formatBrasilia(order.createdAt)} (Brasília)</div>
      {order.requiresAccountReview && <p>Há uma conta com o e-mail desta compra. A associação do acesso está pendente de análise.</p>}
      {order.canReissue && <PurchaseActivationReissue orderId={order.id} onSessionExpired={onSessionExpired} />}
    </li>)}</ul>}
  </section>;
}

function AdminAccess({ onSessionExpired, initialEmail }: Props & { initialEmail: string }) {
  const [email, setEmail] = useState(initialEmail);
  const [reason, setReason] = useState('');
  const [requestId, setRequestId] = useState(() => crypto.randomUUID());
  const [grants, setGrants] = useState<Grant[]>();
  const [feedback, setFeedback] = useState({ message: '', error: '' });
  const [busy, setBusy] = useState(false);
  async function act(grant: boolean) {
    if (busy || !email.trim()) return;
    const request = withTimeout();
    setBusy(true); setFeedback({ message: '', error: '' });
    try {
      if (grant) {
        await mutateLearning('/api/admin/learning/access/manual', { requestId, email, reason });
        setReason(''); setRequestId(crypto.randomUUID());
        setFeedback({ message: 'Acesso concedido.', error: '' });
      }
      setGrants(await readLearning<Grant[]>('/api/admin/learning/access?email=' + encodeURIComponent(email), request.signal));
    } catch (error) {
      setFeedback(current => ({ ...current, error: learningError(error, onSessionExpired) }));
    } finally { request.done(); setBusy(false); }
  }
  return <section className="panel">
    <h2>Acesso de aluno</h2>
    <label>E-mail do aluno<input type="email" value={email} maxLength={254} disabled={busy} onChange={event => {
      setEmail(event.target.value); setGrants(undefined); setRequestId(crypto.randomUUID());
      setFeedback({ message: '', error: '' });
    }} /></label>
    <div className="learning-actions"><button type="button" disabled={busy || !email} onClick={() => void act(false)}>Consultar concessões</button></div>
    <form className="learning-form" onSubmit={event => { event.preventDefault(); void act(true); }}>
      <label>Motivo da concessão manual<textarea value={reason} required maxLength={500} disabled={busy}
        onChange={event => { setReason(event.target.value); setRequestId(crypto.randomUUID()); }} /></label>
      <button type="submit" disabled={busy || !email}>Conceder acesso</button>
    </form>
    {feedback.message && <p role="status">{feedback.message}</p>}
    {feedback.error && <p role="alert">{feedback.error}</p>}
    {grants?.length === 0 && <p>Nenhuma concessão registrada.</p>}
    {grants?.map(grant => <article className="learning-item" key={grant.id}>
      <p>{formatBrasilia(grant.startsAt)} a {formatBrasilia(grant.endsAt)} (Brasília)</p>
      <p>{grant.reason}</p>{grant.revokedAt && <p>Revogada em {formatBrasilia(grant.revokedAt)}</p>}
    </article>)}
  </section>;
}

type ClassRow = { id: string; name: string; capacity: number; enrolled: number; allocatedAt?: string };
type ClassEdit = { id?: string; name?: string; capacity?: number };

export function ClassesPanel({ admin, onSessionExpired }: RoleProps) {
  const { data, error, reload } = useLearning<ClassRow[]>(admin ? '/api/admin/classes' : '/api/student/classes', onSessionExpired);
  const [edit, setEdit] = useState<ClassEdit>();
  const [allocation, setAllocation] = useState<ClassRow>();
  const [roster, setRoster] = useState<string>();
  const [feedback, setFeedback] = useState({ message: '', error: '' });
  const [busy, setBusy] = useState(false);
  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const fields = new FormData(event.currentTarget);
    setBusy(true); setFeedback({ message: '', error: '' });
    try {
      if (allocation) {
        await mutateLearning(`/api/admin/classes/${allocation.id}/allocate`, { email: fields.get('email') });
        setAllocation(undefined);
      } else {
        await mutateLearning('/api/admin/classes', { id: edit?.id, name: fields.get('name'), capacity: Number(fields.get('capacity')) });
        setEdit(undefined);
      }
      reload(); setFeedback({ message: allocation ? 'Alocação registrada.' : 'Turma salva.', error: '' });
    } catch (reason) { setFeedback({ message: '', error: learningError(reason, onSessionExpired) }); }
    finally { setBusy(false); }
  }
  if (!data) return <LoadMessage error={error} reload={reload} />;
  return <>
    {admin && <button type="button" onClick={() => { setAllocation(undefined); setEdit({}); }}>Nova turma</button>}
    {(edit || allocation) && <section className="panel learning-item">
      <h2>{allocation ? `Alocar aluno em ${allocation.name}` : 'Dados da turma'}</h2>
      <form className="learning-form" key={allocation?.id ?? edit?.id ?? 'new'} onSubmit={event => void save(event)}>
        {allocation ? <label>E-mail do aluno<input name="email" type="email" maxLength={254} required /></label> : <>
          <label>Nome<input name="name" defaultValue={edit?.name} maxLength={180} required /></label>
          <label>Vagas<input name="capacity" type="number" min={1} defaultValue={edit?.capacity} required /></label>
        </>}
        <div className="learning-actions">
          <button type="submit" disabled={busy}>Salvar</button>
          <button type="button" disabled={busy} onClick={() => { setEdit(undefined); setAllocation(undefined); }}>Cancelar</button>
        </div>
      </form>
    </section>}
    {feedback.message && <p role="status">{feedback.message}</p>}
    {feedback.error && <p role="alert">{feedback.error}</p>}
    {!data.length && <p>Nenhuma turma disponível.</p>}
    {data.map(item => <article className="panel learning-item" key={item.id}>
      <h2>{item.name}</h2>
      {admin ? <>
        <p>{item.enrolled} de {item.capacity} vagas ocupadas</p>
        <div className="learning-actions">
          <button type="button" onClick={() => { setAllocation(undefined); setEdit(item); }}>Editar turma</button>
          <button type="button" onClick={() => { setEdit(undefined); setAllocation(item); }}>Alocar aluno</button>
          <button type="button" aria-expanded={roster === item.id} onClick={() => setRoster(roster === item.id ? undefined : item.id)}>
            {roster === item.id ? 'Ocultar alunos' : 'Ver alunos'}
          </button>
        </div>
        {roster === item.id && <ClassRoster key={item.id + ':' + item.enrolled} id={item.id} onSessionExpired={onSessionExpired} />}
      </> : item.allocatedAt && <p>Alocação em {formatBrasilia(item.allocatedAt)} (Brasília)</p>}
    </article>)}
  </>;
}

function ClassRoster({ id, onSessionExpired }: Props & { id: string }) {
  const [page, setPage] = useState(0);
  const { data, error, reload } = useLearning<{ items: { email: string | null; allocatedAt: string }[]; hasNext: boolean }>(
    `/api/admin/classes/${id}/enrollments?page=${page}`, onSessionExpired);
  if (!data) return <LoadMessage error={error} reload={reload} />;
  return <>
    {data.items.length ? <ul className="learning-list">{data.items.map(item => <li key={item.email ?? item.allocatedAt}>
      {item.email ?? 'Sem e-mail'} · {formatBrasilia(item.allocatedAt)} (Brasília)
    </li>)}</ul> : <p>Nenhum aluno alocado.</p>}
    {(page > 0 || data.hasNext) && <div className="learning-actions">
      <button type="button" disabled={!page} onClick={() => setPage(value => value - 1)}>Anterior</button>
      <button type="button" disabled={!data.hasNext} onClick={() => setPage(value => value + 1)}>Próxima</button>
    </div>}
  </>;
}

type Ranking = { items: { studentId: string; email: string | null; balance: number }[]; hasNext: boolean };

export function RankingPanel({ onSessionExpired }: Props) {
  const [page, setPage] = useState(0);
  const { data, error, reload } = useLearning<Ranking>(`/api/admin/ranking?page=${page}`, onSessionExpired);
  if (!data) return <LoadMessage error={error} reload={reload} />;
  return <section className="panel">
    <h2>Saldo acumulado por aluno</h2>
    {data.items.length ? <table className="ranking-table"><thead><tr><th scope="col">Aluno</th><th scope="col">Pontos</th></tr></thead>
      <tbody>{data.items.map(item => <tr key={item.studentId}><td>{item.email ?? 'Sem e-mail'}</td><td>{item.balance}</td></tr>)}</tbody>
    </table> : <p>Nenhum aluno cadastrado.</p>}
    <div className="learning-actions">
      <button type="button" disabled={!page} onClick={() => setPage(value => value - 1)}>Anterior</button>
      <button type="button" disabled={!data.hasNext} onClick={() => setPage(value => value + 1)}>Próxima</button>
    </div>
  </section>;
}
