import { useCallback, useEffect, useRef, useState } from 'react';
import {deleteQuestion, getQuestions, tg, type Question, confirmAction} from './api';

const bingoId = Number(new URLSearchParams(location.search).get('bingoId'));

function shuffle<T>(items: T[]): T[] {
  const result = [...items];
  for (let i = result.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [result[i], result[j]] = [result[j], result[i]];
  }
  return result;
}

export default function App() {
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
    getQuestions(bingoId, current.signal)
      .then(r => { setQuestions(shuffle(r.questions)); setCanDelete(r.canDelete); })
      .catch((e: Error) => { if (!current.signal.aborted) setError(e.message); })
      .finally(() => { if (controller.current === current) setLoading(false); });
  }, []);

  useEffect(() => { tg.ready(); tg.expand(); load(); return () => controller.current?.abort(); }, [load]);
  useEffect(() => {
    window.scrollTo(0, 0);
  }, [index]);

  const cancel = () => { controller.current?.abort(); setLoading(false); };

  if (!questions)
    return (
      <main>
        <p>{loading ? 'Loading questions…' : error || 'Loading canceled.'}</p>
        <button onClick={loading ? cancel : load}>{loading ? 'Cancel' : 'Retry'}</button>
      </main>
    );

  const q = questions[index];
  if (!q) return <main><p>There are no questions for this bingo.</p></main>;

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
