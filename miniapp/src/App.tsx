import { useCallback, useEffect, useRef, useState } from 'react';
import {deleteQuestion, getQuestions, getTraining, getTrainingModes, getLinked, type TrainingMode, tg, type Question, type QuestionsResponse, confirmAction} from './api';

const bingoId = Number(new URLSearchParams(location.search).get('bingoId'));

function shuffle<T>(items: T[]): T[] {
  const result = [...items];
  for (let i = result.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [result[i], result[j]] = [result[j], result[i]];
  }
  return result;
}

type Loader = (signal: AbortSignal) => Promise<QuestionsResponse>;
// training: unseen questions go first; ranked: questions with a split pair go first
type Order = 'bingo' | 'training' | 'ranked';


const seenKey = () => `seen:${new Date().toDateString()}`;
function readSeen(): number[] {
  try { return JSON.parse(localStorage.getItem(seenKey()) ?? '[]'); } catch { return []; }
}
function markSeen(id: number) {
  try { localStorage.setItem(seenKey(), JSON.stringify([...new Set([...readSeen(), id])])); } catch { /* storage is optional */ }
}

function arrange(questions: Question[], order: Order): Question[] {
  const mixed = shuffle(questions);
  if (order === 'ranked') return mixed.sort((a, b) => Number(b.split) - Number(a.split));
  if (order === 'bingo') return mixed;
  const seen = new Set(readSeen());
  return mixed.sort((a, b) => Number(seen.has(a.id)) - Number(seen.has(b.id)));
}

export default function App() {
  const [feed, setFeed] = useState<{ load: Loader; order: Order }>();
  const [first, setFirst] = useState('');
  const [second, setSecond] = useState('');

  const [modes, setModes] = useState<TrainingMode[]>([]);
  const [modesError, setModesError] = useState('');

  useEffect(() => {
    tg.ready();
    tg.expand();
    if (!bingoId) getTrainingModes().then(setModes).catch((e: Error) => setModesError(e.message));
  }, []);

  if (bingoId) return <Feed load={signal => getQuestions(bingoId, signal)} order="bingo" />;

  if (feed)
    return <Feed {...feed} onBack={() => setFeed(undefined)} />;

  const a = first.trim(), b = second.trim();
  return (
    <main>
      <h1>Training</h1>
      {modesError && <p role="alert">{modesError}</p>}
      <div className="menu">
        {modes.map(({ key, title }) => (
          <button key={key} onClick={() => setFeed({ load: s => getTraining(key, s), order: 'training' })}>{title}</button>
        ))}
      </div>
      <h1>Тренировать связь</h1>
      <form className="menu" onSubmit={e => {
        e.preventDefault();
        setFeed({ load: s => getLinked(a, b, s), order: 'ranked' });
      }}>
        <input placeholder="корова" value={first} maxLength={60} onChange={e => setFirst(e.target.value)} />
        <input placeholder="оспа" value={second} maxLength={60} onChange={e => setSecond(e.target.value)} />
        <button disabled={a.length < 2 || b.length < 2}>Find questions</button>
      </form>
    </main>
  );
}

function Feed({ load: loader, order, onBack }: { load: Loader; order: Order; onBack?: () => void }) {
  // The first loader wins: a new feed is a new component instance
  const source = useRef(loader);
  const [questions, setQuestions] = useState<Question[]>();
  const [canDelete, setCanDelete] = useState(false);
  const [index, setIndex] = useState(0);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  const [loading, setLoading] = useState(true);
  const controller = useRef<AbortController>();

  const load = useCallback(() => {
    controller.current?.abort();
    const current = (controller.current = new AbortController());
    setError('');
    setLoading(true);
    source.current(current.signal)
      .then(r => { setQuestions(arrange(r.questions, order)); setCanDelete(r.canDelete); })
      .catch((e: Error) => { if (!current.signal.aborted) setError(e.message); })
      .finally(() => { if (controller.current === current) setLoading(false); });
  }, [order]);

  useEffect(() => { load(); return () => controller.current?.abort(); }, [load]);
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [index]);
  const currentId = questions?.[index]?.id;
  useEffect(() => { if (order === 'training' && currentId) markSeen(currentId); }, [order, currentId]);

  const back = onBack && <button className="back" onClick={onBack}>← Menu</button>;

  const cancel = () => { controller.current?.abort(); setLoading(false); };

  if (!questions)
    return (
      <main>
        {back}
        <p>{loading ? 'Loading questions…' : error || 'Loading canceled.'}</p>
        <button onClick={loading ? cancel : load}>{loading ? 'Cancel' : 'Retry'}</button>
      </main>
    );

  const q = questions[index];
  if (!q) return <main>{back}<p>No questions found.</p></main>;

  const remove = () => confirmAction('Delete this question from the bingo?', async ok => {
    if (!ok) return;
    setBusy(true);
    setError('');
    try {
      await deleteQuestion(bingoId, q.id);
      const rest = questions.filter(x => x.id !== q.id);
      setQuestions(rest);
      setIndex(Math.max(0, Math.min(index, rest.length - 1)));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  });

  return (
    <>
      <main>
        {back}
        <QuestionView key={q.id} q={q} />
        {error && <p role="alert">{error}</p>}
      </main>
      <nav>
        <button disabled={busy || index === 0} onClick={() => setIndex(index - 1)}>Prev</button>
        <span>{index + 1} / {questions.length}</span>
        <button disabled={busy || index === questions.length - 1} onClick={() => setIndex(index + 1)}>Next</button>
        {canDelete && <button className="danger" disabled={busy} onClick={remove}>Delete</button>}
      </nav>
    </>
  );
}

function QuestionView({ q }: { q: Question }) {
  const [open, setOpen] = useState(false);
  const date = new Date(q.date).toLocaleDateString('ru-RU', { month: 'long', year: 'numeric' });

  return (
    <article>
      <header>
        <strong>{q.packTitle}</strong>
        <div className="hint">{date}</div>
        {q.split != null && <div className="hint">{q.split ? 'Слова в разных частях вопроса и ответа' : 'Слова по одну сторону'}</div>}
      </header>
      <h1>Вопрос {q.number}</h1>
      {q.additionalMaterialText && <blockquote>{q.additionalMaterialText}</blockquote>}
      {q.additionalMaterialPictureUrl && <img src={q.additionalMaterialPictureUrl} alt="Раздаточный материал" />}
      <p className="question">{q.text}</p>

      {!open ? <button onClick={() => setOpen(true)}>Show answer</button> : (
        <section>
          <Field label="Ответ" value={q.answer} />
          <Field label="Зачёт" value={q.acceptedAnswer} />
          <Field label="Незачёт" value={q.notAcceptedAnswer} />
          <Field label="Комментарий" value={q.comment} />
          {q.commentPictureUrl && <img src={q.commentPictureUrl} alt="Иллюстрация к комментарию" />}
          <Field label="Авторы" value={q.authors?.join(', ')} />
          <Field label="Источники" value={q.sources?.join('\n')} />
        </section>
      )}
    </article>
  );
}

const Field = ({ label, value }: { label: string; value?: string }) =>
  value ? <p><b>{label}:</b> {value}</p> : null;
