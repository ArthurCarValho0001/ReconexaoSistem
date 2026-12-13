import { useCallback, useEffect, useMemo, useState } from 'react';
import { getJson, withTimeout } from './api';
import { formatBrasilia } from './learningApi';
import { ThreeFmResultBody, percent, validResult, type ThreeFmResultView } from './ThreeFmReport';

// Configuração parametrizada do 3FM (D31). Sem editor de expressões: somente vínculos, pesos,
// valores 0–4, direção, faixas, nomes e devolutivas, validados no servidor antes da publicação.
type Band = { min: number; max: number; name: string; text: string };
type Option = { value: string; score: number };
type Question = { questionId: string; dimension: string; pillar: string; weight: number; reverse: boolean; options: Option[] };
type Feedback = { target: string; band: string; text: string };
type Definition = { synthetic: boolean; dimensions: { key: string; name: string }[]; bands: Band[]; questions: Question[]; feedbacks: Feedback[] };
type Issue = { code: string; detail: string | null };
type FormSummary = { id: string; formId: string; activityId: string; registrationVersion: number; status: string; title: string; questionCount: number;
  supported: boolean; published: { number: number; publishedAt: string; synthetic: boolean } | null; versionCount: number; hasDraft: boolean; resultCount: number };
type Catalog = { items: FormSummary[]; approvedBands: Band[]; pillars: { key: string; name: string }[]; questionCount: number; dimensionCount: number };
type FormDetail = { id: string; formId: string; activityId: string; registrationVersion: number; status: string; title: string; supported: boolean;
  questions: { questionId: string; title: string; options: string[] }[];
  draft: { definition: Definition; hash: string; updatedAt: string; updatedBy: string | null } | null;
  versions: { id: string; number: number; publishedAt: string; publishedBy: string | null; synthetic: boolean; definitionHash: string }[];
  syntheticPublicationAllowed: boolean };
type ResultRow = { id: string; student: string | null; calculatedAt: string; versionNumber: number; synthetic: boolean; pillars: { key: string; name: string; display: string; band: string }[] };
type ExactScore = { key: string; name: string; questionCount: number; numerator: string; denominator: string; display: string; band: string };

const approvedScale = ['Nunca', 'Raramente', 'Às vezes', 'Frequentemente', 'Sempre'];
const issueText: Record<string, string> = {
  definition_missing: 'Não há rascunho salvo.', form_unsupported: 'O formulário precisa ter apenas perguntas obrigatórias de escolha única, sem “Outro”.',
  form_question_count: 'O formulário precisa ter exatamente 40 perguntas', dimension_count: 'Configure exatamente cinco dimensões',
  dimension_key_invalid: 'Identificador de dimensão inválido', dimension_key_duplicate: 'Identificador de dimensão repetido',
  dimension_name_invalid: 'Informe o nome da dimensão (até 80 caracteres)', dimension_name_duplicate: 'Nome de dimensão repetido',
  band_count: 'Configure de 2 a 10 faixas', band_limits_invalid: 'Limites da faixa inválidos (0 a 100, até duas casas)',
  band_gap: 'Há lacuna entre as faixas ou elas não cobrem de 0 a 100', band_overlap: 'Há faixas sobrepostas',
  band_name_invalid: 'Informe o nome da faixa (até 40 caracteres)', band_name_duplicate: 'Nome de faixa repetido', band_text_invalid: 'Informe o texto-base da faixa (até 1.000 caracteres)',
  question_count: 'A configuração precisa mapear exatamente 40 perguntas', question_id_missing: 'Pergunta sem identificador',
  question_duplicate: 'Pergunta mapeada mais de uma vez', question_not_in_form: 'Pergunta inexistente no formulário',
  question_dimension_invalid: 'Selecione a dimensão da pergunta', question_pillar_invalid: 'Selecione o pilar da pergunta',
  question_weight_invalid: 'Peso inválido (maior que 0, até 100 e até quatro casas)', option_invalid: 'Alternativa inválida',
  option_duplicate: 'Alternativa repetida', option_not_in_form: 'Alternativa inexistente no formulário', option_score_invalid: 'Atribua um valor de 0 a 4',
  option_unmapped: 'Há alternativa sem valor', question_unmapped: 'Pergunta do formulário sem mapeamento', dimension_empty: 'Dimensão sem perguntas',
  pillar_empty: 'Pilar sem perguntas', feedback_target_invalid: 'Devolutiva com destino ou faixa inválidos', feedback_duplicate: 'Devolutiva repetida',
  feedback_text_invalid: 'Texto de devolutiva inválido (até 1.000 caracteres)',
};
const describeIssue = (issue: Issue) => (issueText[issue.code] ?? issue.code) + (issue.detail ? ` (${issue.detail})` : '');
const answerError: Record<string, string> = {
  answers_incomplete: 'Selecione uma alternativa para todas as perguntas.', answer_unknown_option: 'Há alternativa desconhecida.',
  configuration_invalid: 'Corrija a configuração antes de simular.',
};

async function call<T>(path: string, body?: unknown): Promise<{ status: number; data: T | null }> {
  const request = withTimeout(15000);
  try {
    if (body === undefined) {
      const response = await getJson(path, request.signal);
      return { status: response.status, data: response.ok || response.status === 409 ? await response.json() as T : null };
    }
    const csrf = await getJson('/api/auth/csrf', request.signal);
    if (!csrf.ok) return { status: csrf.status, data: null };
    const { token } = await csrf.json() as { token: string };
    const response = await fetch(path, { method: 'POST', credentials: 'same-origin', signal: request.signal,
      headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token }, body: JSON.stringify(body) });
    const text = await response.text();
    return { status: response.status, data: text ? JSON.parse(text) as T : null };
  } finally { request.done(); }
}

function initialDefinition(detail: FormDetail, bands: Band[]): Definition {
  return {
    synthetic: false,
    dimensions: [1, 2, 3, 4, 5].map(i => ({ key: 'd' + i, name: '' })),
    bands: bands.map(band => ({ ...band })),
    questions: detail.questions.map(question => ({
      questionId: question.questionId, dimension: '', pillar: '', weight: 1, reverse: false,
      options: question.options.map(value => ({ value, score: approvedScale.indexOf(value) })),
    })),
    feedbacks: [],
  };
}

export function ThreeFmAdmin({ onSessionExpired }: { onSessionExpired: () => void }) {
  const [catalog, setCatalog] = useState<Catalog | null>(null);
  const [selected, setSelected] = useState<string | null>(null);
  const [detail, setDetail] = useState<FormDetail | null>(null);
  const [definition, setDefinition] = useState<Definition | null>(null);
  const [dirty, setDirty] = useState(false);
  const [issues, setIssues] = useState<Issue[] | null>(null);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [confirm, setConfirm] = useState(false);
  const [answers, setAnswers] = useState<Record<string, string>>({});
  const [simulation, setSimulation] = useState<ThreeFmResultView & { pillars: ExactScore[]; dimensions: ExactScore[] } | null>(null);
  const [viewing, setViewing] = useState<{ number: number; definition: Definition } | null>(null);
  const [results, setResults] = useState<ResultRow[] | null>(null);
  const [resultDetail, setResultDetail] = useState<{ id: string; student: string | null; versionNumber: number; integrity: boolean; pointsAwarded: number; calculation: ThreeFmResultView & { pillars: ExactScore[]; dimensions: ExactScore[] } } | null>(null);

  const guard = useCallback((status: number) => { if (status === 401) { onSessionExpired(); return true; } return false; }, [onSessionExpired]);

  const loadCatalog = useCallback(async () => {
    try {
      const { status, data } = await call<Catalog>('/api/admin/3fm/forms');
      if (guard(status)) return;
      if (!data || status !== 200) throw new Error('unavailable');
      setCatalog(data);
    } catch { setError('Não foi possível carregar os instrumentos 3FM.'); }
  }, [guard]);

  const loadForm = useCallback(async (id: string) => {
    setError(''); setMessage(''); setSimulation(null); setViewing(null); setConfirm(false); setResultDetail(null);
    try {
      const [{ status, data }, list] = await Promise.all([call<FormDetail>(`/api/admin/3fm/forms/${id}`), call<{ items: ResultRow[] }>(`/api/admin/3fm/results?registrationId=${id}&limit=50`)]);
      if (guard(status) || guard(list.status)) return;
      if (!data) throw new Error('unavailable');
      setDetail(data); setDefinition(data.draft?.definition ?? null); setDirty(false); setIssues(null); setResults(list.data?.items ?? []);
      setAnswers(Object.fromEntries(data.questions.map(q => [q.questionId, q.options[0] ?? ''])));
    } catch { setError('Não foi possível carregar a configuração.'); }
  }, [guard]);

  useEffect(() => { void loadCatalog(); }, [loadCatalog]);
  useEffect(() => { if (selected) void loadForm(selected); }, [selected, loadForm]);

  const titles = useMemo(() => Object.fromEntries((detail?.questions ?? []).map(q => [q.questionId, q.title])), [detail]);
  const pillars = catalog?.pillars ?? [];

  function edit(change: (draft: Definition) => Definition) {
    setDefinition(current => current ? change(current) : current); setDirty(true); setIssues(null); setConfirm(false);
  }
  const setQuestion = (index: number, change: Partial<Question>) => edit(d => ({ ...d, questions: d.questions.map((q, i) => i === index ? { ...q, ...change } : q) }));
  const setBand = (index: number, change: Partial<Band>) => edit(d => ({ ...d, bands: d.bands.map((b, i) => i === index ? { ...b, ...change } : b) }));
  function setFeedback(target: string, band: string, text: string) {
    edit(d => ({ ...d, feedbacks: [...d.feedbacks.filter(f => !(f.target === target && f.band === band)), ...(text.trim() ? [{ target, band, text }] : [])] }));
  }

  async function run(action: () => Promise<void>) {
    if (busy) return;
    setBusy(true); setError(''); setMessage('');
    try { await action(); } catch { setError('Não foi possível concluir a operação. Tente novamente.'); } finally { setBusy(false); }
  }

  const save = () => run(async () => {
    if (!detail || !definition) return;
    const { status, data } = await call<{ hash: string; issues: Issue[] }>(`/api/admin/3fm/forms/${detail.id}/draft`, { definition });
    if (guard(status)) return;
    if (status !== 200 || !data) { setError('O rascunho não foi salvo. Confira os campos.'); return; }
    setIssues(data.issues); setDirty(false);
    setDetail({ ...detail, draft: { definition, hash: data.hash, updatedAt: new Date().toISOString(), updatedBy: null } });
    setMessage(data.issues.length ? 'Rascunho salvo com pendências de validação.' : 'Rascunho salvo e válido para publicação.');
    void loadCatalog();
  });

  const validate = () => run(async () => {
    if (!detail) return;
    const { status, data } = await call<{ valid: boolean; issues: Issue[] }>(`/api/admin/3fm/forms/${detail.id}/draft/validate`, {});
    if (guard(status) || !data) return;
    setIssues(data.issues); setMessage(data.valid ? 'Configuração válida.' : 'A configuração tem pendências.');
  });

  const discard = () => run(async () => {
    if (!detail || !window.confirm('Descartar o rascunho? Versões publicadas e resultados não são alterados.')) return;
    const { status } = await call(`/api/admin/3fm/forms/${detail.id}/draft/discard`, {});
    if (guard(status)) return;
    await loadForm(detail.id); void loadCatalog(); setMessage('Rascunho descartado.');
  });

  const simulate = () => run(async () => {
    if (!detail) return;
    const { status, data } = await call<{ calculation?: ThreeFmResultView & { pillars: ExactScore[]; dimensions: ExactScore[] }; status?: string; issues?: Issue[] }>(
      `/api/admin/3fm/forms/${detail.id}/draft/simulate`, { answers });
    if (guard(status)) return;
    if (status === 200 && data?.calculation && validResult(data.calculation)) { setSimulation(data.calculation); return; }
    setSimulation(null);
    if (data?.issues) setIssues(data.issues);
    setError(answerError[data?.status ?? ''] ?? 'A simulação não foi concluída.');
  });

  const publish = () => run(async () => {
    if (!detail?.draft || dirty) return;
    const { status, data } = await call<{ number?: number; status?: string; issues?: Issue[] }>(`/api/admin/3fm/forms/${detail.id}/publish`,
      { draftHash: detail.draft.hash, confirmPublication: confirm });
    if (guard(status)) return;
    if (status === 201 && data?.number) { await loadForm(detail.id); void loadCatalog(); setMessage(`Versão ${data.number} publicada. Ela não pode ser alterada; mudanças futuras criam nova versão.`); return; }
    if (data?.issues) setIssues(data.issues);
    setError(data?.status === 'synthetic_not_publishable' ? 'Configurações sintéticas de teste não podem ser publicadas neste ambiente.'
      : data?.status === 'draft_changed' ? 'O rascunho mudou. Atualize a página antes de publicar.'
      : data?.status === 'form_not_active' ? 'O formulário não está ativo (por exemplo, em quarentena).'
      : 'A configuração tem pendências e não foi publicada.');
  });

  const view = (id: string, copy: boolean) => run(async () => {
    const { status, data } = await call<{ number: number; definition: Definition }>(`/api/admin/3fm/versions/${id}`);
    if (guard(status) || !data) return;
    if (copy) { setDefinition(data.definition); setDirty(true); setIssues(null); setMessage(`Versão ${data.number} copiada para o rascunho. Salve para registrar as alterações.`); }
    else setViewing({ number: data.number, definition: data.definition });
  });

  const openResult = (id: string) => run(async () => {
    const { status, data } = await call<NonNullable<typeof resultDetail>>(`/api/admin/3fm/results/${id}`);
    if (guard(status) || !data) return;
    setResultDetail(data);
  });

  if (!catalog) return error ? <div className="panel"><p role="alert">{error}</p><button type="button" onClick={() => { setError(''); void loadCatalog(); }}>Tentar novamente</button></div>
    : <p role="status">Carregando…</p>;

  return <div className="tfm-admin">
    {message && <p className="alert" role="status">{message}</p>}
    {error && <p className="alert alert-error" role="alert">{error}</p>}
    <section className="panel" aria-labelledby="tfm-forms-title">
      <h3 id="tfm-forms-title">Instrumentos cadastrados</h3>
      <p className="small">As perguntas são editadas no Google Forms. Aqui ficam os vínculos, pesos, valores, faixas e devolutivas de cada versão, validados antes da publicação. Versões publicadas e resultados anteriores não são alterados; o valor de 10 pontos é fixo e não há concessão manual.</p>
      {catalog.items.length === 0 ? <p>Nenhum formulário 3FM cadastrado. Cadastre-o em Google Forms escolhendo o tipo “3FM com Propósito”.</p> :
        <ul className="report-list">{catalog.items.map(item => <li className="report-entry" key={item.id}>
          <strong>{item.title || item.formId}</strong>
          <p className="small">Atividade {item.activityId} · formulário versão {item.registrationVersion} · {item.questionCount} perguntas · {item.status === 'active' ? 'ativo' : 'em quarentena'}</p>
          <p className="small">{item.published ? `Configuração publicada: versão ${item.published.number}${item.published.synthetic ? ' (sintética de teste)' : ''}` : 'Sem configuração publicada'}
            {item.hasDraft ? ' · rascunho em edição' : ''} · {item.resultCount} resultado(s)</p>
          {!item.supported && <p className="auth-error">Formato incompatível: use apenas perguntas obrigatórias de escolha única, sem “Outro”.</p>}
          <button type="button" disabled={busy} aria-pressed={selected === item.id} onClick={() => setSelected(item.id)}>Configurar</button>
        </li>)}</ul>}
    </section>

    {detail && <section className="panel" aria-labelledby="tfm-config-title">
      <h3 id="tfm-config-title">Configuração · {detail.title || detail.formId}</h3>
      {detail.questions.length !== catalog.questionCount && <p className="auth-error">O formulário tem {detail.questions.length} perguntas; a publicação exige {catalog.questionCount}.</p>}
      {!definition ? <div>
        <p>Não há rascunho. Comece pela metodologia aprovada (escala Nunca=0 a Sempre=4, peso 1 e as cinco faixas) e informe dimensões e pilares de cada pergunta.</p>
        <button type="button" disabled={busy} onClick={() => { setDefinition(initialDefinition(detail, catalog.approvedBands)); setDirty(true); }}>Criar rascunho</button>
      </div> : <>
        <div className="learning-actions">
          <button type="button" disabled={busy || !dirty} onClick={() => { void save(); }}>Salvar rascunho</button>
          <button type="button" disabled={busy || dirty || !detail.draft} onClick={() => { void validate(); }}>Validar</button>
          <button type="button" className="secondary" disabled={busy || !detail.draft} onClick={() => { void discard(); }}>Descartar rascunho</button>
        </div>
        {dirty && <p className="small" role="status">Há alterações não salvas.</p>}
        {issues && (issues.length === 0 ? <p className="alert" role="status">Nenhuma pendência encontrada.</p> :
          <div className="tfm-issues" role="alert"><strong>{issues.length} pendência(s):</strong><ul>{issues.slice(0, 40).map((issue, i) => <li key={i}>{describeIssue(issue)}</li>)}</ul></div>)}

        <label className="google-check"><input type="checkbox" checked={definition.synthetic} disabled={busy}
          onChange={event => edit(d => ({ ...d, synthetic: event.target.checked }))} />
          Configuração sintética de teste (nunca é publicada como instrumento oficial fora do ambiente de testes).</label>

        <details open>
          <summary>Dimensões ({definition.dimensions.length})</summary>
          <div className="tfm-grid-form">{definition.dimensions.map((dimension, index) => <label key={dimension.key}>Dimensão {index + 1} ({dimension.key})
            <input value={dimension.name} maxLength={80} disabled={busy} placeholder="Nome definido pela coordenação"
              onChange={event => edit(d => ({ ...d, dimensions: d.dimensions.map((x, i) => i === index ? { ...x, name: event.target.value } : x) }))} />
          </label>)}</div>
        </details>

        <details>
          <summary>Faixas de classificação ({definition.bands.length})</summary>
          <p className="small">Limite inferior inclusivo e superior exclusivo; a última faixa inclui 100. A classificação usa o valor exato, antes do arredondamento.</p>
          {definition.bands.map((band, index) => <fieldset className="tfm-band" key={index}>
            <legend>Faixa {index + 1}</legend>
            <label>De<input type="number" min={0} max={100} step={0.01} value={band.min} disabled={busy} onChange={event => setBand(index, { min: Number(event.target.value) })} /></label>
            <label>Até<input type="number" min={0} max={100} step={0.01} value={band.max} disabled={busy} onChange={event => setBand(index, { max: Number(event.target.value) })} /></label>
            <label>Nome<input value={band.name} maxLength={40} disabled={busy} onChange={event => setBand(index, { name: event.target.value })} /></label>
            <label className="tfm-wide">Texto-base<textarea rows={2} maxLength={1000} value={band.text} disabled={busy} onChange={event => setBand(index, { text: event.target.value })} /></label>
          </fieldset>)}
          <button type="button" className="secondary" disabled={busy} onClick={() => edit(d => ({ ...d, bands: catalog.approvedBands.map(b => ({ ...b })) }))}>Restaurar faixas aprovadas</button>
        </details>

        <details>
          <summary>Perguntas e alternativas ({definition.questions.length})</summary>
          <div className="tfm-table-wrap"><table className="ranking-table tfm-table">
            <thead><tr><th scope="col">Pergunta</th><th scope="col">Dimensão</th><th scope="col">Pilar</th><th scope="col">Peso</th><th scope="col">Invertida</th><th scope="col">Valores das alternativas</th></tr></thead>
            <tbody>{definition.questions.map((question, index) => <tr key={question.questionId}>
              <th scope="row"><span className="small">{question.questionId}</span><br />{titles[question.questionId] ?? 'Fora do formulário'}</th>
              <td><select aria-label={`Dimensão da pergunta ${question.questionId}`} value={question.dimension} disabled={busy} onChange={event => setQuestion(index, { dimension: event.target.value })}>
                <option value="">Selecione</option>{definition.dimensions.map(d => <option key={d.key} value={d.key}>{d.name || d.key}</option>)}</select></td>
              <td><select aria-label={`Pilar da pergunta ${question.questionId}`} value={question.pillar} disabled={busy} onChange={event => setQuestion(index, { pillar: event.target.value })}>
                <option value="">Selecione</option>{pillars.map(p => <option key={p.key} value={p.key}>{p.name}</option>)}</select></td>
              <td><input aria-label={`Peso da pergunta ${question.questionId}`} type="number" min={0.0001} max={100} step={0.0001} value={question.weight} disabled={busy}
                onChange={event => setQuestion(index, { weight: Number(event.target.value) })} /></td>
              <td><input aria-label={`Pontuação invertida na pergunta ${question.questionId}`} type="checkbox" checked={question.reverse} disabled={busy}
                onChange={event => setQuestion(index, { reverse: event.target.checked })} /></td>
              <td><div className="tfm-options">{question.options.map((option, o) => <label key={option.value}>{option.value}
                <select aria-label={`Valor de “${option.value}” na pergunta ${question.questionId}`} value={option.score} disabled={busy}
                  onChange={event => setQuestion(index, { options: question.options.map((x, i) => i === o ? { ...x, score: Number(event.target.value) } : x) })}>
                  <option value={-1}>—</option>{[0, 1, 2, 3, 4].map(n => <option key={n} value={n}>{n}</option>)}</select>
              </label>)}</div></td>
            </tr>)}</tbody>
          </table></div>
        </details>

        <details>
          <summary>Devolutivas específicas (opcionais)</summary>
          <p className="small">Sem texto específico, a devolutiva usa o texto-base da faixa. Não use linguagem diagnóstica ou de aprovação.</p>
          {[...pillars.map(p => ({ target: 'pillar:' + p.key, name: 'Pilar ' + p.name })),
            ...definition.dimensions.map(d => ({ target: 'dimension:' + d.key, name: 'Dimensão ' + (d.name || d.key) }))].map(target => <details key={target.target} className="tfm-nested">
            <summary>{target.name}</summary>
            {definition.bands.map(band => <label key={band.name} className="tfm-wide">{band.name}
              <textarea rows={2} maxLength={1000} disabled={busy} value={definition.feedbacks.find(f => f.target === target.target && f.band === band.name)?.text ?? ''}
                onChange={event => setFeedback(target.target, band.name, event.target.value)} />
            </label>)}
          </details>)}
        </details>

        <details>
          <summary>Simulação de resultados</summary>
          <p className="small">Usa o rascunho salvo. Nada é gravado e nenhum ponto é concedido.</p>
          <div className="learning-actions">{approvedScale.map((label, score) => <button type="button" className="secondary" key={label} disabled={busy}
            onClick={() => setAnswers(Object.fromEntries(definition.questions.map(q => [q.questionId, q.options.find(o => o.score === score)?.value ?? q.options[0]?.value ?? ''])))}>
            Todas com valor {score}</button>)}</div>
          <div className="tfm-sim">{definition.questions.map(question => <label key={question.questionId}>{question.questionId}
            <select value={answers[question.questionId] ?? ''} disabled={busy} onChange={event => setAnswers({ ...answers, [question.questionId]: event.target.value })}>
              {question.options.map(option => <option key={option.value} value={option.value}>{option.value}</option>)}</select>
          </label>)}</div>
          <button type="button" disabled={busy || dirty || !detail.draft} onClick={() => { void simulate(); }}>Simular</button>
          {simulation && <ExactTable calculation={simulation} />}
        </details>

        <div className="tfm-publish">
          <h4>Publicação</h4>
          {!detail.syntheticPublicationAllowed && definition.synthetic && <p className="auth-error">Este ambiente não publica configurações sintéticas.</p>}
          <label className="google-check"><input type="checkbox" checked={confirm} disabled={busy || dirty} onChange={event => setConfirm(event.target.checked)} />
            Revisei a configuração. Ela será publicada como nova versão imutável e usada nas próximas importações; resultados anteriores permanecem inalterados.</label>
          <button type="button" disabled={busy || dirty || !confirm || !detail.draft} onClick={() => { void publish(); }}>Publicar nova versão</button>
        </div>
      </>}

      <h4>Histórico de versões</h4>
      {detail.versions.length === 0 ? <p>Nenhuma versão publicada.</p> : <ul className="report-list">{detail.versions.map(version => <li className="report-entry" key={version.id}>
        <strong>Versão {version.number}{version.synthetic ? ' · sintética de teste' : ''}</strong>
        <p className="small">Publicada em {formatBrasilia(version.publishedAt)} por {version.publishedBy ?? 'administrador'} · código {version.definitionHash.slice(0, 12)}</p>
        <button type="button" className="secondary" disabled={busy} onClick={() => { void view(version.id, false); }}>Ver configuração</button>
        <button type="button" className="secondary" disabled={busy} onClick={() => { void view(version.id, true); }}>Copiar para o rascunho</button>
      </li>)}</ul>}
      {viewing && <div className="tfm-view" aria-label={`Configuração da versão ${viewing.number}`}>
        <h5>Versão {viewing.number} (somente leitura)</h5>
        <p className="small">Dimensões: {viewing.definition.dimensions.map(d => `${d.key} = ${d.name}`).join('; ')}</p>
        <p className="small">Faixas: {viewing.definition.bands.map(b => `${b.name} [${b.min}–${b.max}${b.max === 100 ? ']' : ')'}`).join('; ')}</p>
        <p className="small">Perguntas: {viewing.definition.questions.length}; pesos diferentes de 1: {viewing.definition.questions.filter(q => q.weight !== 1).length}; invertidas: {viewing.definition.questions.filter(q => q.reverse).length}; devolutivas específicas: {viewing.definition.feedbacks.length}</p>
        <button type="button" className="secondary" onClick={() => setViewing(null)}>Fechar</button>
      </div>}

      <h4>Resultados</h4>
      {!results || results.length === 0 ? <p>Nenhum resultado importado.</p> : <div className="tfm-table-wrap"><table className="ranking-table">
        <thead><tr><th scope="col">Aluno</th><th scope="col">Data</th><th scope="col">Versão</th>{pillars.map(p => <th scope="col" key={p.key}>{p.name}</th>)}<th scope="col"><span className="sr-only">Ações</span></th></tr></thead>
        <tbody>{results.map(row => <tr key={row.id}>
          <td>{row.student ?? 'Conta removida'}</td><td>{formatBrasilia(row.calculatedAt)}</td><td>{row.versionNumber}{row.synthetic ? ' (sintética)' : ''}</td>
          {pillars.map(p => { const item = row.pillars.find(x => x.key === p.key); return <td key={p.key}>{item ? `${percent(item.display)} · ${item.band}` : '—'}</td>; })}
          <td><button type="button" className="secondary" disabled={busy} onClick={() => { void openResult(row.id); }}>Detalhar</button></td>
        </tr>)}</tbody>
      </table></div>}
      {resultDetail && <div className="tfm-view">
        <h5>Resultado de {resultDetail.student ?? 'conta removida'} · versão {resultDetail.versionNumber}</h5>
        <p className="small">{resultDetail.integrity ? 'Integridade do resultado conferida.' : 'Falha na conferência de integridade do resultado.'} Pontos da conclusão: {resultDetail.pointsAwarded}.</p>
        <ExactTable calculation={resultDetail.calculation} />
        <ThreeFmResultBody result={resultDetail.calculation} />
        <button type="button" className="secondary" onClick={() => setResultDetail(null)}>Fechar</button>
      </div>}
    </section>}
  </div>;
}

function ExactTable({ calculation }: { calculation: { pillars: ExactScore[]; dimensions: ExactScore[] } }) {
  return <div className="tfm-table-wrap"><table className="ranking-table">
    <caption className="small">Numerador Σ(resposta × peso) e denominador 4 × Σ(pesos) preservados</caption>
    <thead><tr><th scope="col">Grupo</th><th scope="col">Perguntas</th><th scope="col">Numerador</th><th scope="col">Denominador</th><th scope="col">Resultado</th><th scope="col">Classificação</th></tr></thead>
    <tbody>{[...calculation.pillars.map(s => ({ ...s, group: 'Pilar' })), ...calculation.dimensions.map(s => ({ ...s, group: 'Dimensão' }))].map(item =>
      <tr key={item.group + item.key}><th scope="row">{item.group} {item.name}</th><td>{item.questionCount}</td><td>{item.numerator}</td><td>{item.denominator}</td><td>{percent(item.display)}</td><td>{item.band}</td></tr>)}</tbody>
  </table></div>;
}
