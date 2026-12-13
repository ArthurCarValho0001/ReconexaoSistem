import { useState, type FormEvent } from 'react';
import { NativeStudentInstrument } from './NativeFormsPanel';
import { learningError, LoadMessage, mutateLearning, readLearning, useLearning } from './learningApi';
import { PrivateFileUpload } from './PrivateFileUpload';
import { withTimeout } from './api';
import { LearningVideoDisclosure, LocalVideoRegistration } from './LearningVideoPanel';

type Module = { id: string; level: number; title: string; description: string; position: number; published: boolean };
type Lesson = { id: string; moduleId: string; title: string; description: string; position: number; published: boolean; archived: boolean; videoId: string | null };
type Material = { id: string; moduleId: string; title: string; ebook: boolean; published: boolean };
type Exercise = { registrationId: string; activityId: string; moduleId: string | null; lessonId: string | null; completed: boolean };
type NativeExercise = { id: string; activityId: string; moduleId: string | null; lessonId: string | null; completed: boolean };
type Catalog = { nativeExercises?: NativeExercise[]; modules: Module[]; lessons: Lesson[]; materials: Material[]; exercises?: Exercise[]; localVideoEnabled?: boolean; materialUploadEnabled?: boolean };
type Mode = 'modules' | 'lessons' | 'materials';
type Editor = { mode: Mode; id?: string };
type Props = { admin: boolean; onSessionExpired: () => void };

export function LearningCatalogPanel({ admin, onSessionExpired }: Props) {
  const { data, error, reload } = useLearning<Catalog>(admin ? '/api/admin/catalog' : '/api/student/catalog', onSessionExpired);
  const [editor, setEditor] = useState<Editor>();
  const [openNative, setOpenNative] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const edit = (next: Editor) => { setSaved(false); setEditor(next); };
  if (!data) return <LoadMessage error={error} reload={reload} />;
  if (openNative && !admin) return <NativeStudentInstrument id={openNative} onSessionExpired={onSessionExpired} onBack={() => { setOpenNative(null); reload(); }} />;
  return <>
    {admin && <div className="learning-actions">
      <button type="button" onClick={() => edit({ mode: 'modules' })}>Novo módulo</button>
      <button type="button" disabled={!data.modules.length} onClick={() => edit({ mode: 'lessons' })}>Nova aula</button>
      <button type="button" disabled={!data.modules.length} onClick={() => edit({ mode: 'materials' })}>Novo material</button>
    </div>}
    {editor && <CatalogEditor key={editor.mode + (editor.id ?? '')} catalog={data} editor={editor} onSessionExpired={onSessionExpired}
      onCancel={() => setEditor(undefined)} onSave={() => { setEditor(undefined); setSaved(true); reload(); }} />}
    {saved && <p role="status">Registro salvo.</p>}
    {data.modules.length === 0 && <p>Nenhum módulo disponível.</p>}
    {data.modules.map(module => <article className="panel learning-item" key={module.id}>
      <p className="eyebrow">Reconexão {module.level === 1 ? 'I' : 'II'}{admin && (module.published ? ' · Publicado' : ' · Rascunho')}</p>
      <h2>{module.title}</h2>
      <p className="learning-text">{module.description}</p>
      {(data.exercises ?? []).filter(item => item.moduleId === module.id).map(item =>
        <CatalogExercise key={item.registrationId} item={item} admin={admin} onSessionExpired={onSessionExpired} />)}
      {(data.nativeExercises ?? []).filter(item => item.moduleId === module.id).map(item => <NativeCatalogExercise key={item.id} item={item} admin={admin} onOpen={setOpenNative} />)}
      {admin && <button type="button" onClick={() => edit({ mode: 'modules', id: module.id })}>Editar módulo</button>}
      <ul className="learning-list">
        {data.lessons.filter(lesson => lesson.moduleId === module.id).map(lesson => <li key={lesson.id}>
          <h3>{lesson.title}</h3>
          <p className="learning-text">{lesson.description}</p>
          {(data.exercises ?? []).filter(item => item.lessonId === lesson.id).map(item =>
            <CatalogExercise key={item.registrationId} item={item} admin={admin} onSessionExpired={onSessionExpired} />)}
          {(data.nativeExercises ?? []).filter(item => item.lessonId === lesson.id).map(item => <NativeCatalogExercise key={item.id} item={item} admin={admin} onOpen={setOpenNative} />)}
          {admin && <><p>{lesson.archived ? 'Arquivada' : lesson.published ? 'Publicada' : 'Rascunho'}</p>
            <div className="learning-actions">
              <button type="button" onClick={() => edit({ mode: 'lessons', id: lesson.id })}>Editar aula</button>
            </div>
            {data.localVideoEnabled && (lesson.videoId ? <><p>ID do MP4 local {lesson.videoId}</p><PrivateFileUpload kind="MP4" id={lesson.videoId} onSessionExpired={onSessionExpired} /></>
              : <LocalVideoRegistration lessonId={lesson.id} onSaved={reload} onSessionExpired={onSessionExpired} />)}
          </>}
          {!admin && lesson.videoId && <LearningVideoDisclosure id={lesson.videoId} label="Assistir à aula" onSessionExpired={onSessionExpired} />}
        </li>)}
        {data.materials.filter(material => material.moduleId === module.id).map(material => <li key={material.id}>
          <span>{material.ebook ? 'E-book' : 'Material de apoio'} · {material.title}</span>
          {admin ? <div><p>{material.published ? 'Publicado' : 'Rascunho'} · ID do arquivo {material.id}</p>
            <button type="button" onClick={() => edit({ mode: 'materials', id: material.id })}>Editar material</button>
            {data.materialUploadEnabled && !material.published && <PrivateFileUpload kind="PDF" id={material.id} onSessionExpired={onSessionExpired} />}</div>
            : <div><a href={`/api/student/catalog/materials/${encodeURIComponent(material.id)}/download`}>Baixar PDF</a></div>}
        </li>)}
      </ul>
    </article>)}
  </>;
}

function CatalogExercise({ item, admin, onSessionExpired }: Props & { item: Exercise }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function open() {
    if (busy) return;
    const request = withTimeout();
    setBusy(true); setError('');
    try {
      const { formUrl } = await readLearning<{ formUrl: string }>(`/api/student/forms/${encodeURIComponent(item.registrationId)}/open`, request.signal);
      const url = new URL(formUrl);
      if (url.origin !== 'https://docs.google.com' || !url.pathname.startsWith('/forms/')) throw new Error();
      window.location.assign(url.href);
    } catch (reason) { setError(learningError(reason, onSessionExpired)); }
    finally { request.done(); setBusy(false); }
  }
  return <div><p>Exercício · {item.activityId}{item.completed && ' · Concluído'}</p>
    {!admin && !item.completed && <button type="button" disabled={busy} onClick={open}>Abrir exercício</button>}
    {error && <p role="alert">{error}</p>}
  </div>;
}

function CatalogEditor({ catalog, editor, onCancel, onSave, onSessionExpired }: {
  catalog: Catalog; editor: Editor; onCancel: () => void; onSave: () => void; onSessionExpired: () => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const { mode, id } = editor;
  const module = mode === 'modules' ? catalog.modules.find(item => item.id === id) : undefined;
  const lesson = mode === 'lessons' ? catalog.lessons.find(item => item.id === id) : undefined;
  const material = mode === 'materials' ? catalog.materials.find(item => item.id === id) : undefined;
  const current = module ?? lesson ?? material;
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const fields = new FormData(event.currentTarget);
    const state = String(fields.get('state'));
    const common = { id, title: fields.get('title'), published: state === 'published' };
    const description = fields.get('description');
    const position = Number(fields.get('position'));
    const moduleId = fields.get('module');
    const payload = mode === 'modules' ? { ...common, level: Number(fields.get('level')), description, position }
      : mode === 'lessons' ? { ...common, moduleId, description, position, archived: state === 'archived' }
      : { ...common, moduleId, ebook: fields.has('ebook') };
    setBusy(true); setError('');
    try { await mutateLearning('/api/admin/catalog/' + mode, payload); onSave(); }
    catch (reason) { setError(learningError(reason, onSessionExpired)); }
    finally { setBusy(false); }
  }
  return <section className="panel">
    <h2>{id ? 'Editar' : 'Cadastrar'} {mode === 'modules' ? 'módulo' : mode === 'lessons' ? 'aula' : 'material'}</h2>
    <form className="learning-form" onSubmit={event => void submit(event)}>
      <label>Título<input name="title" defaultValue={current?.title} maxLength={180} required /></label>
      {mode === 'modules' ? <label>Nível<select name="level" defaultValue={module?.level ?? 1}>
        <option value="1">Reconexão I</option><option value="2">Reconexão II</option>
      </select></label> : <label>Módulo<select name="module" defaultValue={lesson?.moduleId ?? material?.moduleId} required>
        {catalog.modules.map(item => <option value={item.id} key={item.id}>{item.title}</option>)}
      </select></label>}
      {mode === 'materials' ? <label><input type="checkbox" name="ebook" defaultChecked={material?.ebook} /> E-book</label> : <>
        <label>Descrição<textarea name="description" defaultValue={module?.description ?? lesson?.description} maxLength={4000} rows={4} /></label>
        <label>Ordem<input name="position" type="number" min={0} defaultValue={module?.position ?? lesson?.position ?? 0} required /></label>
      </>}
      <label>Estado<select name="state" defaultValue={lesson?.archived ? 'archived' : current?.published ? 'published' : 'draft'}>
        <option value="draft">Rascunho</option><option value="published">Publicado</option>
        {mode === 'lessons' && <option value="archived">Arquivada</option>}
      </select></label>
      {error && <p role="alert">{error}</p>}
      <div className="learning-actions">
        <button type="submit" disabled={busy}>Salvar</button>
        <button type="button" disabled={busy} onClick={onCancel}>Cancelar edição</button>
      </div>
    </form>
  </section>;
}

function NativeCatalogExercise({ item, admin, onOpen }: { item: NativeExercise; admin: boolean; onOpen: (id: string) => void }) {
  return <div><p>Exercício no Reconexão · {item.activityId}{item.completed && ' · Concluído'}</p>{!admin && <button type="button" onClick={() => onOpen(item.id)}>{item.completed ? 'Ver conclusão do exercício' : 'Responder exercício no Reconexão'}</button>}</div>;
}
