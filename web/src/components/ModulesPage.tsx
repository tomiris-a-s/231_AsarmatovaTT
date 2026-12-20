// Конвертер пакетов задач. Задание 3.
// Подключаемые модули: что установлено и как добавить новый.

import { useRef, useState } from 'react';
import { api } from '../api/client';
import type { Modules } from '../api/types';
import { useAuth } from '../auth/AuthContext';
import { useToasts } from './Toasts';
import { Busy, Empty, Notice, NoticeList, Stat, TableWrap, formatDate } from './common';

export function ModulesPage({
  modules,
  onChanged,
}: {
  modules: Modules;
  onChanged: (modules: Modules) => void;
}) {
  const { isAdmin } = useAuth();
  const toasts = useToasts();
  const [busy, setBusy] = useState<'reload' | 'install' | null>(null);
  const input = useRef<HTMLInputElement>(null);

  async function reload() {
    setBusy('reload');

    try {
      const updated = await api.reloadModules();
      onChanged(updated);
      toasts.ok(`Папка перечитана: модулей ${updated.modules.length}`);
    } catch (e) {
      toasts.error(e instanceof Error ? e.message : 'Не удалось перечитать папку');
    } finally {
      setBusy(null);
    }
  }

  async function install(file: File) {
    setBusy('install');

    try {
      const updated = await api.installModule(file);
      onChanged(updated);
      toasts.ok(`Модуль ${file.name} установлен`);
    } catch (e) {
      toasts.error(e instanceof Error ? e.message : 'Не удалось установить модуль');
    } finally {
      setBusy(null);
    }
  }

  const readable = modules.formats.filter((f) => f.canRead).length;
  const writable = modules.formats.filter((f) => f.canWrite).length;

  return (
    <div className="page">
      <section className="card">
        <header className="card-head">
          <div>
            <h2>Модули преобразования</h2>
            <p className="muted">
              Приложение не знает форматов само — они приходят модулями. Положите сборку
              в папку модулей, и она подхватится сама; кнопка рядом нужна, только чтобы
              не ждать.
            </p>
          </div>

          {isAdmin && (
            <div className="row tight">
              <button
                onClick={() => input.current?.click()}
                disabled={busy !== null}
                title="Файл .dll с классом, реализующим IConversionPlugin"
              >
                <Busy busy={busy === 'install'}>Установить модуль (.dll)</Busy>
              </button>
              <button className="ghost" onClick={reload} disabled={busy !== null}>
                <Busy busy={busy === 'reload'}>Перечитать папку</Busy>
              </button>
              <input
                ref={input}
                type="file"
                accept=".dll"
                hidden
                onChange={(e) => {
                  const file = e.target.files?.[0];
                  e.target.value = '';
                  if (file) void install(file);
                }}
              />
            </div>
          )}
        </header>

        <div className="stats">
          <Stat value={modules.modules.length} label="модулей подключено" />
          <Stat value={readable} label="форматов читается" />
          <Stat value={writable} label="форматов записывается" />
          <Stat
            value={readable * writable}
            label="направлений доступно"
            hint="Каждый читаемый формат можно записать в каждый записываемый"
          />
        </div>

        <div className="path-line">
          Папка модулей: <span className="mono">{modules.directory}</span>
        </div>

        {isAdmin && (
          <p className="muted small">
            Что загружать: собранную библиотеку <span className="mono">.dll</span> с классом,
            который реализует <span className="mono">IConversionPlugin</span> — например,{' '}
            <span className="mono">ProblemConverter.Formats.Krsu.dll</span> из папки модулей.
            Файл с уже установленным именем не принимается: загруженная сборка занята
            до перезапуска приложения.
          </p>
        )}

        {modules.modules.length === 0 ? (
          <Empty
            title="Модулей нет"
            hint="Приложение сейчас не умеет ни одного формата."
          />
        ) : (
          <TableWrap>
            <table className="table">
              <thead>
                <tr>
                  <th>Модуль</th>
                  <th>Версия</th>
                  <th>Читает</th>
                  <th>Записывает</th>
                  <th>Файл</th>
                  <th>Загружен</th>
                </tr>
              </thead>
              <tbody>
                {modules.modules.map((module) => (
                  <tr key={module.file + module.name}>
                    <td>
                      <strong>{module.name}</strong>
                      <div className="muted small">{module.description}</div>
                    </td>
                    <td>{module.version}</td>
                    <td>
                      {module.reads.map((f) => (
                        <span className="chip chip-plain" key={f}>
                          {f}
                        </span>
                      ))}
                    </td>
                    <td>
                      {module.writes.map((f) => (
                        <span className="chip chip-plain" key={f}>
                          {f}
                        </span>
                      ))}
                    </td>
                    <td className="mono small">{module.file}</td>
                    <td className="small">{formatDate(module.loadedAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
        )}

        <NoticeList
          kind="error"
          title="Файлы, которые не удалось загрузить"
          items={modules.failed.map((f) => `${f.file}: ${f.error}`)}
          open
        />

        {!isAdmin && (
          <Notice kind="info">
            Устанавливать модули может только администратор.
          </Notice>
        )}
      </section>

      <section className="card">
        <h2>Доступные форматы</h2>

        <TableWrap>
          <table className="table">
            <thead>
              <tr>
                <th>Формат</th>
                <th>Чтение</th>
                <th>Запись</th>
                <th>Даёт модуль</th>
              </tr>
            </thead>
            <tbody>
              {modules.formats.map((format) => (
                <tr key={format.format}>
                  <td>
                    <strong>{format.format}</strong>
                  </td>
                  <td>{format.canRead ? <span className="yes">да</span> : '—'}</td>
                  <td>{format.canWrite ? <span className="yes">да</span> : '—'}</td>
                  <td className="muted">{format.plugin}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </TableWrap>
      </section>
    </div>
  );
}
