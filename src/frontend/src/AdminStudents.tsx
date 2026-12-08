import { useState } from 'react';
import { formatBrasilia, LoadMessage, useLearning } from './learningApi';

type Student = { id: string; email: string; lastLoginAt: string | null; activeUntil: string | null;
  initialCompleted: boolean; points: number; classes: string[] };

export function AdminStudents({ onSessionExpired, onAccess }: { onSessionExpired: () => void; onAccess: (email: string) => void }) {
  const [search, setSearch] = useState('');
  const [term, setTerm] = useState('');
  const [page, setPage] = useState(0);
  const { data, error, reload } = useLearning<{ items: Student[]; hasNext: boolean }>(
    `/api/admin/students?page=${page}&search=${encodeURIComponent(term)}`, onSessionExpired);
  return <section className="panel">
    <form className="learning-form" onSubmit={event => { event.preventDefault(); setTerm(search.trim()); setPage(0); }}>
      <label>Buscar por e-mail<input value={search} maxLength={256} onChange={event => setSearch(event.target.value)} /></label>
      <button type="submit">Buscar alunos</button>
    </form>
    {!data ? <LoadMessage error={error} reload={reload} /> : <>
      {data.items.length === 0 && <p>Nenhum aluno encontrado.</p>}
      <ul className="learning-list">{data.items.map(student => <li key={student.id}>
        <h2>{student.email}</h2>
        <p>{student.activeUntil ? `Acesso até ${formatBrasilia(student.activeUntil)} (Brasília)` : 'Sem acesso vigente'}</p>
        <p>{student.initialCompleted ? 'Inicial concluído' : 'Inicial pendente'} · {student.points} pontos</p>
        <p>{student.classes.join(', ') || 'Sem turma'}</p>
        <p>{student.lastLoginAt ? `Último login em ${formatBrasilia(student.lastLoginAt)} (Brasília)` : 'Sem data de login registrada'}</p>
        <button type="button" onClick={() => onAccess(student.email)}>Gerenciar acesso</button>
      </li>)}</ul>
      <div className="learning-actions">
        {page > 0 && <button onClick={() => setPage(page - 1)}>Página anterior</button>}
        {data.hasNext && <button onClick={() => setPage(page + 1)}>Próxima página</button>}
      </div>
    </>}
  </section>;
}
