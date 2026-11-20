import type { ReactNode } from 'react';
import logo from './assets/reconexao-symbol.svg';
import { Brand } from './AppShell';

// Tela de entrada no estilo `.welcome` do protótipo, com o acesso real no lugar das escolhas demonstrativas.
export function Welcome({ connection, children }: { connection: ReactNode; children: ReactNode }) {
  return <div className="welcome">
    <div className="welcome-top"><Brand light /><span className="eyebrow">PLATAFORMA RECONEXÃO</span></div>
    <main className="welcome-main">
      <div className="welcome-content">
        <div className="welcome-emblem">
          <img className="welcome-logo" src={logo} alt="Símbolo Reconexão: acolhimento e crescimento" width={142} height={146} />
        </div>
        <h1>Reconexão</h1>
        <p className="lead">Uma plataforma para acompanhar jornadas, organizar conteúdos e conectar pessoas.</p>
        <div className="welcome-access">{children}</div>
        {connection}
      </div>
    </main>
    <div className="welcome-foot">Reconexão I e II</div>
  </div>;
}
