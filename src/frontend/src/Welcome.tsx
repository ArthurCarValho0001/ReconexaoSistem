import type { ReactNode } from 'react';
import logo from './assets/reconexao-symbol.svg';
import { Brand } from './AppShell';

// Tela de entrada no estilo `.welcome` do protótipo, com o acesso real no lugar das escolhas demonstrativas.
export function Welcome({ connection, children }: { connection: ReactNode; children: ReactNode }) {
  return <div className="welcome">
    <div className="welcome-top"><Brand light /></div>
    <main className="welcome-main">
      <div className="welcome-content">
        <div className="welcome-emblem">
          <img className="welcome-logo" src={logo} alt="Símbolo Reconexão: acolhimento e crescimento" width={142} height={146} />
        </div>
        <h1>Reconexão</h1>
        <div className="welcome-access">{children}</div>
        <details className="welcome-terms">
          <summary>Como funciona o acesso</summary>
          <p>A compra inicial pode ser parcelada. Após a confirmação do pagamento, você recebe o convite para ativar a conta.
            O acesso vale por dois anos a partir da ativação, com garantia mínima de seis meses.</p>
          <p>Com acesso vigente, 200 pontos liberam o Reconexão II sem nova compra. A renovação é opcional, por mais dois anos.
            O valor é informado antes do pagamento e não há cobrança recorrente automática.</p>
        </details>
        {connection}
      </div>
    </main>
  </div>;
}
