// Конвертер пакетов задач. Задание 3.

import { useCallback, useEffect, useState } from 'react';
import { api } from './api/client';
import type { Modules } from './api/types';
import { useAuth } from './auth/AuthContext';
import { ConvertPage } from './components/ConvertPage';
import { LoginPage } from './components/LoginPage';
import { ModulesPage } from './components/ModulesPage';
import { UsersPage } from './components/UsersPage';
import { Notice, Spinner } from './components/common';

type Tab = 'convert' | 'modules' | 'users';

const TABS: { id: Tab; title: string; adminOnly?: boolean }[] = [
  { id: 'convert', title: 'Конвертация' },
  { id: 'modules', title: 'Модули' },
  { id: 'users', title: 'Пользователи', adminOnly: true },
];

export function App() {
  const { user, loading, logout, isAdmin } = useAuth();
  const [tab, setTab] = useState<Tab>('convert');
  const [modules, setModules] = useState<Modules | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadModules = useCallback(async () => {
    try {
      setModules(await api.modules());
      setError(null);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Не удалось получить список модулей');
    }
  }, []);

  useEffect(() => {
    if (user) void loadModules();
  }, [user, loadModules]);

  // Модуль, положенный в папку, подхватывается сервером сам. Чтобы список
  // не устаревал, он обновляется при переходе на вкладку и при возврате
  // в окно браузера.
  useEffect(() => {
    if (!user) return;

    void loadModules();

    function onVisible() {
      if (document.visibilityState === 'visible') void loadModules();
    }

    document.addEventListener('visibilitychange', onVisible);
    return () => document.removeEventListener('visibilitychange', onVisible);
  }, [user, tab, loadModules]);

  if (loading) return <Spinner text="Проверка входа…" />;
  if (!user) return <LoginPage />;

  const visibleTabs = TABS.filter((t) => !t.adminOnly || isAdmin);

  // Вкладка берётся из разрешённых: иначе после смены пользователя
  // обычный пользователь увидел бы страницу администратора.
  const active: Tab = visibleTabs.some((t) => t.id === tab) ? tab : 'convert';

  return (
    <div className="app">
      <header className="top">
        <div className="brand">Конвертер пакетов задач</div>

        <nav className="tabs" aria-label="Разделы">
          {visibleTabs.map((item) => (
            <button
              key={item.id}
              className={active === item.id ? 'tab active' : 'tab'}
              onClick={() => setTab(item.id)}
              aria-current={active === item.id ? 'page' : undefined}
            >
              {item.title}
            </button>
          ))}
        </nav>

        <div className="who">
          <span className="avatar" aria-hidden="true">
            {user.userName.slice(0, 1).toUpperCase()}
          </span>
          <div className="who-text">
            <span className="user-name">{user.userName}</span>
            <span className={`badge ${isAdmin ? 'badge-admin' : 'badge-user'}`}>
              {isAdmin ? 'администратор' : 'пользователь'}
            </span>
          </div>
          <button className="ghost" onClick={() => void logout()}>
            Выйти
          </button>
        </div>
      </header>

      <main>
        {error && <Notice kind="error">{error}</Notice>}

        {!modules ? (
          <Spinner text="Загрузка модулей…" />
        ) : active === 'convert' ? (
          <ConvertPage formats={modules.formats} />
        ) : active === 'modules' ? (
          <ModulesPage modules={modules} onChanged={setModules} />
        ) : (
          <UsersPage formats={modules.formats} />
        )}
      </main>
    </div>
  );
}
