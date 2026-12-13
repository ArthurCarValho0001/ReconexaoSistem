export type NativeOption = { id: string; label: string; value?: number | null };
export type NativeQuestion = { id: string; title: string; type: 'short' | 'long' | 'single' | 'multiple' | 'boolean' | 'scale'; required: boolean; options: NativeOption[]; min?: number | null; max?: number | null; dimension?: string | null; pillar?: string | null; weight: number; reverse: boolean };
export type NativeContent = { title: string; description: string; synthetic: boolean; questions: NativeQuestion[]; dimensions: { key: string; name: string }[]; feedbacks: { target: string; band: string; text: string }[] };
export type NativeAnswers = Record<string, string[]>;

export function NativeFormFields({ questions, answers, onChange, disabled = false, prefix = 'native' }: { questions: NativeQuestion[]; answers: NativeAnswers; onChange: (answers: NativeAnswers) => void; disabled?: boolean; prefix?: string }) {
  return <div className="native-fields">{questions.map((q, index) => {
    const values = answers[q.id] ?? [];
    const set = (next: string[]) => onChange({ ...answers, [q.id]: next });
    const id = `${prefix}-${q.id}`;
    const options = q.type === 'boolean' ? [{ id: 'true', label: 'Sim' }, { id: 'false', label: 'Não' }] : q.options;
    return <fieldset key={q.id} disabled={disabled} className="native-question">
      <legend>{index + 1}. {q.title || 'Pergunta sem título'}{q.required && ' *'}</legend>
      {q.type === 'short' && <><label className="sr-only" htmlFor={id}>Sua resposta</label><input id={id} maxLength={500} value={values[0] ?? ''} onChange={e => set(e.target.value ? [e.target.value] : [])} /></>}
      {q.type === 'long' && <><label className="sr-only" htmlFor={id}>Sua resposta</label><textarea id={id} rows={4} maxLength={4000} value={values[0] ?? ''} onChange={e => set(e.target.value ? [e.target.value] : [])} /></>}
      {(q.type === 'single' || q.type === 'multiple' || q.type === 'boolean') && options.map(o => <label className="native-choice" key={o.id}>
        <input type={q.type === 'multiple' ? 'checkbox' : 'radio'} name={id} value={o.id} checked={values.includes(o.id)} onChange={e => set(q.type === 'multiple' ? e.target.checked ? [...values, o.id] : values.filter(v => v !== o.id) : [o.id])} />{o.label}
      </label>)}
      {q.type === 'scale' && <><label htmlFor={id}>Escolha de {q.min ?? 0} a {q.max ?? 10}</label><input id={id} type="number" step="any" min={q.min ?? 0} max={q.max ?? 10} value={values[0] ?? ''} onChange={e => set(e.target.value ? [e.target.value] : [])} /></>}
    </fieldset>;
  })}</div>;
}

