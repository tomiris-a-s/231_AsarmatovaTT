// Конвертер пакетов задач. Задание 3.
// Единственное место, которое знает, как разговаривать с сервером.

import type {
  Conversion,
  ConvertResponse,
  LoginResponse,
  Modules,
  Package,
  Right,
  Role,
  Target,
  User,
} from './types';

const BASE = '/api';

/// Ошибка от сервера с понятным текстом и кодом ответа.
export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

let token: string | null = localStorage.getItem('converter.token');

export function setToken(value: string | null): void {
  token = value;
  if (value) localStorage.setItem('converter.token', value);
  else localStorage.removeItem('converter.token');
}

export function hasToken(): boolean {
  return token !== null;
}

function authHeaders(): Record<string, string> {
  return token ? { Authorization: `Bearer ${token}` } : {};
}

/// Разбирает ответ: при ошибке достаёт из тела поле error.
async function parse<T>(response: Response): Promise<T> {
  if (response.status === 204) return undefined as T;

  const text = await response.text();
  const body = text.length > 0 ? safeJson(text) : null;

  if (!response.ok) throw new ApiError(errorMessage(body, response.status), response.status);

  return body as T;
}

/// Сервер отвечает на ошибку объектом с полем error; если его нет,
/// берётся общий текст по коду ответа.
function errorMessage(body: unknown, status: number): string {
  if (body && typeof body === 'object' && 'error' in body) {
    const value = (body as { error?: unknown }).error;
    if (typeof value === 'string' && value.length > 0) return value;
  }

  return defaultMessage(status);
}

function safeJson(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return null;
  }
}

function defaultMessage(status: number): string {
  if (status === 401) return 'Нужно войти в приложение';
  if (status === 403) return 'Недостаточно прав';
  if (status === 404) return 'Не найдено';
  return `Ошибка сервера (${status})`;
}

async function get<T>(path: string): Promise<T> {
  return parse<T>(await fetch(BASE + path, { headers: authHeaders() }));
}

async function send<T>(path: string, method: string, body?: unknown): Promise<T> {
  return parse<T>(
    await fetch(BASE + path, {
      method,
      headers: { ...authHeaders(), 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
    }),
  );
}

async function upload<T>(path: string, form: FormData): Promise<T> {
  return parse<T>(await fetch(BASE + path, { method: 'POST', headers: authHeaders(), body: form }));
}

export const api = {
  // --- вход ---
  async login(userName: string, password: string): Promise<LoginResponse> {
    const result = await send<LoginResponse>('/auth/login', 'POST', { userName, password });
    setToken(result.token);
    return result;
  },

  async logout(): Promise<void> {
    try {
      await send<void>('/auth/logout', 'POST');
    } finally {
      setToken(null);
    }
  },

  me: () => get<User>('/auth/me'),

  // --- модули и форматы ---
  modules: () => get<Modules>('/modules'),
  reloadModules: () => send<Modules>('/modules/reload', 'POST'),

  installModule(file: File): Promise<Modules> {
    const form = new FormData();
    form.append('file', file);
    return upload<Modules>('/modules', form);
  },

  // --- пакеты ---
  uploadPackage(file: File, format: string): Promise<Package> {
    const form = new FormData();
    form.append('file', file);
    if (format) form.append('format', format);
    return upload<Package>('/packages', form);
  },

  packages: () => get<Package[]>('/packages'),
  targets: (id: string) => get<Target[]>(`/packages/${id}/targets`),

  convert: (id: string, targetFormat: string) =>
    send<ConvertResponse>(`/packages/${id}/convert`, 'POST', { targetFormat }),

  // --- результаты ---
  conversions: () => get<Conversion[]>('/conversions'),

  /// Скачивание идёт с маркером в заголовке, поэтому файл берётся
  /// запросом, а не обычной ссылкой.
  async download(conversion: Conversion): Promise<void> {
    const response = await fetch(`${BASE}/conversions/${conversion.id}/download`, {
      headers: authHeaders(),
    });

    if (!response.ok) throw new ApiError(defaultMessage(response.status), response.status);

    const blob = await response.blob();
    const url = URL.createObjectURL(blob);

    const link = document.createElement('a');
    link.href = url;
    link.download = conversion.fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();

    URL.revokeObjectURL(url);
  },

  // --- управление пользователями ---
  users: () => get<User[]>('/admin/users'),

  createUser: (userName: string, password: string, role: Role, rights: Right[]) =>
    send<User>('/admin/users', 'POST', { userName, password, role, rights }),

  setRights: (userName: string, rights: Right[]) =>
    send<User>(`/admin/users/${encodeURIComponent(userName)}/rights`, 'PUT', { rights }),

  setRole: (userName: string, role: Role) =>
    send<User>(`/admin/users/${encodeURIComponent(userName)}/role`, 'PUT', { role }),

  setPassword: (userName: string, password: string) =>
    send<void>(`/admin/users/${encodeURIComponent(userName)}/password`, 'PUT', { password }),

  deleteUser: (userName: string) =>
    send<void>(`/admin/users/${encodeURIComponent(userName)}`, 'DELETE'),
};
