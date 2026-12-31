export interface Question {
  id: number; packTitle: string; date: string; number: number; text: string;
  additionalMaterialText?: string; additionalMaterialPictureUrl?: string;
  answer: string; acceptedAnswer?: string; notAcceptedAnswer?: string;
  comment?: string; commentPictureUrl?: string;
  authors?: string[]; sources?: string[];
  split?: boolean | null;
}
export interface QuestionsResponse { canDelete: boolean; questions: Question[] }

declare global {
  interface Window {
    Telegram: { WebApp: {
      initData: string; ready(): void; expand(): void;
      showConfirm(message: string, callback: (ok: boolean) => void): void;
    } };
  }
}
export const tg = window.Telegram.WebApp;

const outsideTelegram = import.meta.env.DEV && !tg.initData;

async function request(path: string, method = 'GET', signal?: AbortSignal) {
  
  const initData = outsideTelegram ? (import.meta.env.VITE_DEV_INIT_DATA || 'dev') : tg.initData;
  
  const res = await fetch(`${import.meta.env.VITE_API_URL}${path}`, {
    method, signal, headers: { Authorization: `tma ${initData}` },
  });
  if (res.status === 401) throw new Error('Session expired. Reopen the app from the bot.');
  if (res.status === 403) throw new Error('You are not allowed to delete questions.');
  if (!res.ok) {
    const body = await res.json().catch(() => null);
    throw new Error(body?.error ?? `Request failed (${res.status}). Try again.`);
  }
  return res;
}

export const getQuestions = (bingoId: number, signal?: AbortSignal): Promise<QuestionsResponse> =>
  request(`/bingos/${bingoId}/questions`, 'GET', signal).then(r => r.json());

export type TrainingMode = { key: string; title: string };

export const getTrainingModes = (): Promise<TrainingMode[]> =>
  request('/training', 'GET').then(r => r.json());

export const getTraining = (mode: string, signal?: AbortSignal): Promise<QuestionsResponse> =>
  request(`/training/${mode}`, 'GET', signal).then(r => r.json());

export const getLinked = (first: string, second: string, signal?: AbortSignal): Promise<QuestionsResponse> =>
  request(`/link?${new URLSearchParams({ first, second })}`, 'GET', signal).then(r => r.json());

export const deleteQuestion = (bingoId: number, id: number) =>
  request(`/bingos/${bingoId}/questions/${id}`, 'DELETE');

export const confirmAction = (message: string, callback: (ok: boolean) => void) =>
    outsideTelegram ? callback(window.confirm(message)) : tg.showConfirm(message, callback);