import { useState, type ReactNode } from 'react';
import logo from './assets/reconexao-symbol.svg';
import { Icon, type IconName } from './Icon';
import { GooglePanel } from './GooglePanel';
import { ReportsPanel } from './ReportsPanel';
import { StudentEntryPanel } from './StudentEntryPanel';
import { AdminDashboard } from './AdminDashboard';
import { AdminStudents } from './AdminStudents';
import { CommunityPanel } from './CommunityPanel';
import { LearningCatalogPanel } from './LearningCatalogPanel';
import { LearningEventsPanel } from './LearningEventsPanel';
import { AccessPanel, ClassesPanel, HomeAccessWarning, RankingPanel } from './OperationsPanels';
import { ThreeFmReport } from './ThreeFmReport';
import { ThreeFmAdmin } from './ThreeFmAdmin';

export type Session = { id: string; email: string; role: 'aluno' | 'admin' };
type Page = 'home' | 'dashboard' | 'reports' | 'google' | 'catalog' | 'events' | 'classes' | 'access' | 'ranking' | 'community' | 'students' | 'threefm';
type MenuItem = [Page, string, IconName];

// Somente páginas já implementadas entram no menu; as demais seções do protótipo chegam com suas entregas.
const googlePage: MenuItem = ['google', 'Vínculo Google', 'grid'];
const catalogPage: MenuItem = ['catalog', 'Conteúdos', 'file'];
const eventsPage: MenuItem = ['events', 'Reuniões e avisos', 'grid'];
const classesPage: MenuItem = ['classes', 'Turmas', 'grid'];
const accessPage: MenuItem = ['access', 'Acesso', 'file'];
const communityPage: MenuItem = ['community', 'Comunidade', 'grid'];
const threeFmPage: MenuItem = ['threefm', '3FM com Propósito', 'file'];
const studentMenu: MenuItem[] = [['home', 'Visão geral', 'home'], threeFmPage, catalogPage, eventsPage, classesPage, communityPage, accessPage, googlePage];
const adminMenu: MenuItem[] = [
  ['reports', 'Relatos dos alunos', 'file'],
  ['dashboard', 'Indicadores', 'home'],
  ['students', 'Alunos', 'grid'],
  catalogPage,
  eventsPage,
  classesPage,
  communityPage,
  accessPage,
  ['ranking', 'Ranking', 'grid'],
  ['google', 'Google Forms', 'grid'],
  threeFmPage,
];

export function Brand({ light = false }: { light?: boolean }) {
  return <div className={light ? 'brand brand-light' : 'brand'}>
    <img className="brand-logo" src={logo} alt="" width={44} height={46} />
    <span className="brandname">Reconexão</span>
  </div>;
}

function PageHead({ admin, title, children }: { admin: boolean; title: string; children?: ReactNode }) {
  return <div className="page-head"><div>
    <div className="eyebrow">{admin ? 'PAINEL ADMINISTRATIVO' : 'ÁREA DO ALUNO'}</div>
    <h1>{title}</h1>
    {children && <p>{children}</p>}
  </div></div>;
}

type Props = {
  session: Session; busy: boolean; message: string; error: string;
  onLogout: () => void; onSessionExpired: () => void;
};

export function AppShell({ session, busy, message, error, onLogout, onSessionExpired }: Props) {
  const admin = session.role === 'admin';
  const [studentEmail, setStudentEmail] = useState('');
  const menu = admin ? adminMenu : studentMenu;
  const [page, setPage] = useState<Page>(() =>
    new URLSearchParams(window.location.search).has('googleAttempt') ? 'google' : menu[0][0]);
  const current = menu.find(item => item[0] === page) ?? menu[0];
  const initials = session.email.slice(0, 2).toUpperCase();

  let content: ReactNode;
  if (current[0] === 'google') content = <>
    <PageHead admin={admin} title={current[1]} />
    <GooglePanel session={session} onSessionExpired={onSessionExpired} />
  </>;
  else if (current[0] === 'students' && admin) content = <>
    <PageHead admin title="Alunos" />
    <AdminStudents onSessionExpired={onSessionExpired} onAccess={email => { setStudentEmail(email); setPage('access'); }} />
  </>;
  else if (current[0] === 'threefm') content = <>
    <PageHead admin={admin} title="3FM com Propósito" />
    {admin ? <ThreeFmAdmin onSessionExpired={onSessionExpired} /> : <ThreeFmReport onSessionExpired={onSessionExpired} />}
  </>;
  else if (current[0] === 'community') content = <>
    <PageHead admin={admin} title={current[1]} />
    <CommunityPanel admin={admin} onSessionExpired={onSessionExpired} />
  </>;
  else if (current[0] === 'dashboard') content = <>
    <PageHead admin title="Indicadores" />
    <AdminDashboard onSessionExpired={onSessionExpired} />
  </>;
  else if (current[0] === 'catalog' || current[0] === 'events' || current[0] === 'classes' || current[0] === 'access' || current[0] === 'ranking') content = <>
    <PageHead admin={admin} title={current[1]} />
    {current[0] === 'catalog' && <LearningCatalogPanel admin={admin} onSessionExpired={onSessionExpired} />}
    {current[0] === 'events' && <LearningEventsPanel admin={admin} onSessionExpired={onSessionExpired} />}
    {current[0] === 'classes' && <ClassesPanel admin={admin} onSessionExpired={onSessionExpired} />}
    {current[0] === 'access' && <AccessPanel admin={admin} initialEmail={studentEmail} onSessionExpired={onSessionExpired} />}
    {current[0] === 'ranking' && <RankingPanel onSessionExpired={onSessionExpired} />}
  </>;
  else if (admin) content = <>
    <PageHead admin title="Relatos dos alunos" />
    <ReportsPanel session={session} onSessionExpired={onSessionExpired} />
  </>;
  else content = <>
    <PageHead admin={false} title="Visão geral" />
    <HomeAccessWarning onSessionExpired={onSessionExpired} onAccess={() => setPage('access')} />
    <StudentEntryPanel session={session} onSessionExpired={onSessionExpired} />
  </>;

  return <div className="shell">
    <aside className="sidebar">
      <Brand light />
      <div className="nav-label">{admin ? 'Administração' : 'Aprendizagem'}</div>
      <nav className="nav-items" aria-label="Navegação principal">
        {menu.map(([id, label, icon]) => <button key={id} type="button" className={id === current[0] ? 'nav-item active' : 'nav-item'}
          aria-current={id === current[0] ? 'page' : undefined} onClick={() => setPage(id)}>
          <Icon name={icon} />{label}
        </button>)}
      </nav>
      <div className="sidebar-bottom account" aria-labelledby="account-title">
        <h2 id="account-title" className="eyebrow">Sua conta</h2>
        <p>{session.email}</p>
        <p>Perfil: {admin ? 'Administrador' : 'Aluno'}</p>
        <button type="button" disabled={busy} onClick={onLogout}><Icon name="back" /> Sair</button>
      </div>
    </aside>
    <section className="workspace">
      <header className="topbar">
        <span className="breadcrumb">Reconexão / {current[1]}</span>
        <div className="topbar-right"><span className="avatar" aria-hidden="true">{initials}</span></div>
      </header>
      <main className="content" id="main-content">
        {message && <p className="alert" role="status">{message}</p>}
        {error && <p className="alert alert-error" role="alert">{error}</p>}
        {content}
      </main>
    </section>
  </div>;
}
