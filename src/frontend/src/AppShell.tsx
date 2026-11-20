import { useState, type ReactNode } from 'react';
import logo from './assets/reconexao-symbol.svg';
import { Icon, type IconName } from './Icon';
import { PointsPanel } from './PointsPanel';
import { AdminRanking } from './AdminRanking';
import { AdminReports, ReportForm } from './ReportsPanel';

export type Session = { id: string; email: string; role: 'aluno' | 'admin' };
type Page = 'home' | 'reports' | 'ranking';
type MenuItem = [Page, string, IconName];

// Somente páginas já implementadas entram no menu; as demais seções do protótipo chegam com suas entregas.
const studentMenu: MenuItem[] = [['home', 'Visão geral', 'home']];
const adminMenu: MenuItem[] = [['reports', 'Relatos dos alunos', 'file'], ['ranking', 'Ranking de engajamento', 'chart']];

export function Brand({ light = false }: { light?: boolean }) {
  return <div className={light ? 'brand brand-light' : 'brand'}>
    <img className="brand-logo" src={logo} alt="" width={44} height={46} />
    <span className="brandname">Reconexão</span>
  </div>;
}

function PageHead({ admin, title, children }: { admin: boolean; title: string; children: ReactNode }) {
  return <div className="page-head"><div>
    <div className="eyebrow">{admin ? 'PAINEL ADMINISTRATIVO' : 'ÁREA DO ALUNO'}</div>
    <h1>{title}</h1>
    <p>{children}</p>
  </div></div>;
}

type Props = {
  session: Session; busy: boolean; message: string; error: string;
  onLogout: () => void; onSessionExpired: () => void;
};

export function AppShell({ session, busy, message, error, onLogout, onSessionExpired }: Props) {
  const admin = session.role === 'admin';
  const menu = admin ? adminMenu : studentMenu;
  const [page, setPage] = useState<Page>(menu[0][0]);
  const current = menu.find(item => item[0] === page) ?? menu[0];
  const initials = session.email.slice(0, 2).toUpperCase();

  let content: ReactNode;
  if (!admin) content = <>
    <PageHead admin={false} title="Olá!">Acompanhe seus pontos e compartilhe, se quiser, como você está.</PageHead>
    <PointsPanel onSessionExpired={onSessionExpired} />
    <ReportForm onSessionExpired={onSessionExpired} />
  </>;
  else if (current[0] === 'ranking') content = <>
    <PageHead admin title="Ranking de engajamento">Pontos de participação dos alunos, do maior para o menor saldo.</PageHead>
    <AdminRanking onSessionExpired={onSessionExpired} />
  </>;
  else content = <>
    <PageHead admin title="Relatos dos alunos">Somente leitura. Autor, data e texto de cada relato enviado.</PageHead>
    <AdminReports onSessionExpired={onSessionExpired} />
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
