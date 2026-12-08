import { useEffect, useState } from 'react';
import { getJson, integer, withTimeout } from './api';
import { formatBrasilia } from './learningApi';

type Counts = { students: number; initialCompleted: number; pointsTargetReached: number; activeAccess?: number;
  withoutRecentPoints?: number; lastLoginAtLeast30DaysAgo?: number; unknownLastLogin?: number;
  latestMeeting?: { title: string; startsAt: string; clicks: number } | null };

function isCounts(value: unknown): value is Counts {
  if (!value || typeof value !== 'object') return false;
  const { lastLoginAtLeast30DaysAgo: inactive, unknownLastLogin: unknown } = value as Record<string, unknown>;
  const { students, initialCompleted, pointsTargetReached, activeAccess, withoutRecentPoints, latestMeeting } = value as Record<string, unknown>;
  if (latestMeeting != null) {
    if (typeof latestMeeting !== 'object') return false;
    const meeting = latestMeeting as Record<string, unknown>;
    if (typeof meeting.title !== 'string' || typeof meeting.startsAt !== 'string' || !Number.isFinite(Date.parse(meeting.startsAt)) ||
      !integer(meeting.clicks) || meeting.clicks < 0) return false;
  }
  return integer(students) && students >= 0 &&
    ((inactive === undefined && unknown === undefined) || (integer(inactive) && inactive >= 0 &&
      integer(unknown) && unknown >= 0 && inactive + unknown <= students)) &&
    integer(initialCompleted) && initialCompleted >= 0 && initialCompleted <= students &&
    integer(pointsTargetReached) && pointsTargetReached >= 0 && pointsTargetReached <= students &&
    (activeAccess === undefined || integer(activeAccess) && activeAccess >= 0 && activeAccess <= students) &&
    (withoutRecentPoints === undefined || integer(withoutRecentPoints) && withoutRecentPoints >= 0 && withoutRecentPoints <= students);
}

export function AdminDashboard({ onSessionExpired }: { onSessionExpired: () => void }) {
  const [counts, setCounts] = useState<Counts | null>(null);
  const [error, setError] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    const request = withTimeout();
    setError(false);
    async function load() {
      try {
        const response = await getJson('/api/admin/dashboard', request.signal);
        if (!active) return;
        if (response.status === 401) { onSessionExpired(); return; }
        if (!response.ok) throw new Error('unavailable');
        const data: unknown = await response.json();
        if (!isCounts(data)) throw new Error('invalid');
        if (active) setCounts(data);
      } catch {
        if (active) setError(true);
      } finally {
        request.done();
      }
    }
    void load();
    return () => { active = false; request.cancel(); };
  }, [attempt, onSessionExpired]);

  if (error) return <section className="panel">
    <p role="alert">Não foi possível carregar os indicadores.</p>
    <button type="button" onClick={() => setAttempt(value => value + 1)}>Tentar novamente</button>
  </section>;
  if (!counts) return <p role="status">Carregando indicadores…</p>;

  return <section className="panel dashboard-counts" aria-label="Indicadores de alunos">
    <p><strong>{counts.students}</strong> alunos cadastrados</p>
    {counts.activeAccess !== undefined && <div>
      <label htmlFor="dashboard-access">Alunos com acesso vigente</label>
      <span>{counts.activeAccess} de {counts.students}</span>
      <progress id="dashboard-access" max={Math.max(counts.students, 1)} value={counts.activeAccess} />
    </div>}
    <div>
      <label htmlFor="dashboard-initial">Concluíram o questionário inicial</label>
      <span>{counts.initialCompleted} de {counts.students}</span>
      <progress id="dashboard-initial" max={Math.max(counts.students, 1)} value={counts.initialCompleted} />
    </div>
    {counts.withoutRecentPoints !== undefined && <div>
      <label htmlFor="dashboard-recent-points">Sem pontuação registrada nos últimos 30 dias</label>
      <span>{counts.withoutRecentPoints} de {counts.students}</span>
      <progress id="dashboard-recent-points" max={Math.max(counts.students, 1)} value={counts.withoutRecentPoints} />
    </div>}
    {counts.lastLoginAtLeast30DaysAgo !== undefined && <div>
      <label htmlFor="dashboard-last-login">Último login há pelo menos 30 dias</label>
      <span>{counts.lastLoginAtLeast30DaysAgo} de {counts.students}</span>
      <progress id="dashboard-last-login" max={Math.max(counts.students, 1)} value={counts.lastLoginAtLeast30DaysAgo} />
      <p>Alunos sem data de login registrada: {counts.unknownLastLogin}.</p>
    </div>}
    {counts.latestMeeting && <div>
      <h3>Última reunião · {counts.latestMeeting.title}</h3>
      <p>{formatBrasilia(counts.latestMeeting.startsAt)} (Brasília)</p>
      <p>{counts.latestMeeting.clicks} cliques registrados no link</p>
    </div>}
    <div>
      <label htmlFor="dashboard-target">Atingiram a meta de pontos do Reconexão II</label>
      <span>{counts.pointsTargetReached} de {counts.students}</span>
      <progress id="dashboard-target" max={Math.max(counts.students, 1)} value={counts.pointsTargetReached} />
    </div>
  </section>;
}
