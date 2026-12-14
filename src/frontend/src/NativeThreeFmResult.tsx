export type ThreeFmScore = { key: string; name: string; percent: number; display: number; band: string; text: string; roundedAtBoundary?: boolean };
export type NativeThreeFmCalculation = { general?: ThreeFmScore | null; dimensions: ThreeFmScore[]; pillars: ThreeFmScore[]; pillarHighlights?: string[]; pillarOpportunities?: string[] };
const number = (n: number) => Number(n).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
export function NativeThreeFmResult({ result }: { result: NativeThreeFmCalculation }) {
  const pillars = result.pillars ?? [];
  const point = (percent: number, i: number) => { const a = -Math.PI / 2 + i * 2 * Math.PI / Math.max(1, pillars.length); return `${150 + Math.cos(a) * percent},${150 + Math.sin(a) * percent}`; };
  const names = (keys?: string[]) => pillars.filter(p => keys?.includes(p.key)).map(p => p.name).join(', ');
  return <section className="native-results" aria-label="Resultado 3FM com Propósito">
    <h2>3FM com Propósito</h2><p>Mapa de desenvolvimento pessoal. Finalidade educacional de autoconhecimento; não é diagnóstico clínico.</p>
    {result.general && <div className="alert"><strong>Resultado geral: {number(result.general.display)}% · {result.general.band}</strong><p>{result.general.text}</p></div>}
    {pillars.length > 0 && <svg className="native-radar" viewBox="0 0 300 300" role="img" aria-label={`Mapa dos pilares: ${pillars.map(p => `${p.name} ${number(p.display)} por cento`).join('; ')}`}>
      {[25, 50, 75, 100].map(n => <polygon key={n} points={pillars.map((_, i) => point(n, i)).join(' ')} fill="none" stroke="#b8ccc2" />)}
      {pillars.map((p, i) => <line key={p.key} x1="150" y1="150" x2={point(100, i).split(',')[0]} y2={point(100, i).split(',')[1]} stroke="#b8ccc2" />)}
      <polygon points={pillars.map((p, i) => point(Math.max(0, Math.min(100, p.percent)), i)).join(' ')} fill="#246e6b44" stroke="#246e6b" strokeWidth="3" />
      {pillars.map((p, i) => <text key={p.key} x={point(122, i).split(',')[0]} y={point(122, i).split(',')[1]} textAnchor="middle" dominantBaseline="middle" fill="#082e56" fontSize="13">{p.name}</text>)}
    </svg>}
    <h3>Pilares</h3>{pillars.map(p => <Score key={p.key} score={p} />)}
    {names(result.pillarHighlights) && <p><strong>Destaques:</strong> {names(result.pillarHighlights)}</p>}
    {names(result.pillarOpportunities) && <p><strong>Oportunidades:</strong> {names(result.pillarOpportunities)}</p>}
    <h3>Dimensões</h3>{(result.dimensions ?? []).map(p => <Score key={p.key} score={p} />)}
  </section>;
}
function Score({ score: p }: { score: ThreeFmScore }) { return <article className="native-score"><strong>{p.name}: {number(p.display)}% · {p.band}</strong><meter min={0} max={100} value={p.percent} aria-label={`${p.name}, ${number(p.display)} por cento`} /><p>{p.text}</p>{p.roundedAtBoundary && <p className="small">A classificação usa o valor anterior ao arredondamento exibido.</p>}</article>; }
