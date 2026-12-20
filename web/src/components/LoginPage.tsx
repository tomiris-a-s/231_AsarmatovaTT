// Конвертер пакетов задач. Задание 3.

import { useState } from 'react';
import type { FormEvent } from 'react';
import { useAuth } from '../auth/AuthContext';
import { Busy, Notice } from './common';

export function LoginPage() {
  const { login } = useAuth();
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setError(null);
    setBusy(true);

    try {
      await login(userName.trim(), password);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Не удалось войти');
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="login-page">
      <form className="card login-card" onSubmit={submit}>
        <div className="login-head">
          <h1>Конвертер пакетов задач</h1>
        </div>

        <p className="muted small">
          Преобразование пакетов олимпиадных задач из одного формата в другой.
          Набор форматов задаётся подключёнными модулями.
        </p>

        <label htmlFor="login-name">Имя пользователя</label>
        <input
          id="login-name"
          value={userName}
          onChange={(e) => setUserName(e.target.value)}
          autoComplete="username"
          autoFocus
          required
        />

        <label htmlFor="login-password">Пароль</label>
        <input
          id="login-password"
          type="password"
          value={password}
          onChange={(e) => setPassword(e.target.value)}
          autoComplete="current-password"
          required
        />

        {error && <Notice kind="error">{error}</Notice>}

        <button type="submit" disabled={busy || userName.trim() === '' || password === ''}>
          <Busy busy={busy}>{busy ? 'Проверка…' : 'Войти'}</Busy>
        </button>

        <div className="login-hint">
          Учётные записи для проверки работы: <strong>admin / 123</strong> — администратор,{' '}
          <strong>user / 123</strong> — пользователь с одним правом PCMS2 → KRSU.
        </div>
      </form>
    </div>
  );
}
