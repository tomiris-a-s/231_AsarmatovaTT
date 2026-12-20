// Конвертер пакетов задач. Задание 3.
// Сведения о загруженном пакете: главное крупно, подробности рядом.

import type { Package } from '../api/types';
import {
  Field,
  Notice,
  NoticeList,
  Stat,
  TableWrap,
  formatBytes,
  formatDate,
  formatTime,
} from './common';

export function PackageCard({ pkg, onClear }: { pkg: Package; onClear: () => void }) {
  const summary = pkg.summary;

  return (
    <section className="card">
      <header className="card-head">
        <div>
          <h2>{summary?.title ?? pkg.fileName}</h2>
          <div className="muted small">
            {pkg.fileName} · {formatBytes(pkg.sizeBytes)} · загружен {formatDate(pkg.uploadedAt)}
          </div>
        </div>

        <div className="row tight">
          <span className={`badge ${pkg.isValid ? 'badge-ok' : 'badge-bad'}`}>
            {pkg.isValid ? pkg.format : 'не прошёл проверку'}
          </span>
          <button className="ghost" onClick={onClear}>
            Загрузить другой
          </button>
        </div>
      </header>

      <NoticeList kind="error" title="Пакет не прошёл проверку" items={pkg.errors} open />

      {summary && (
        <>
          <div className="stats">
            <Stat value={summary.testCount} label="тестов объявлено" />
            <Stat
              value={`${summary.testsWithFiles} из ${summary.testCount}`}
              label="с файлами"
              tone={summary.testsWithFiles < summary.testCount ? 'warn' : 'ok'}
              hint="Остальные тесты создаёт генератор при сборке задачи"
            />
            <Stat value={summary.groups.length} label="групп тестов" />
            <Stat value={formatTime(summary.timeLimitMs) ?? '—'} label="на тест" />
            <Stat
              value={summary.memoryLimitBytes ? formatBytes(summary.memoryLimitBytes) : '—'}
              label="памяти"
            />
            <Stat value={summary.fileCount} label="файлов в пакете" />
          </div>

          <details className="details" open>
            <summary>Подробности о задаче</summary>

            <div className="fields">
              <Field label="Короткое имя" value={summary.shortName} />
              <Field label="Автор" value={summary.author} />
              <Field label="Язык условия" value={summary.language} />
              <Field label="Версия пакета" value={summary.revision} />
              <Field label="Ввод" value={summary.inputFile} />
              <Field label="Вывод" value={summary.outputFile} />
              <Field label="Интерактивная" value={summary.isInteractive ? 'да' : undefined} />
              <Field label="Программа проверки" value={summary.checker} />
              <Field label="Решений" value={summary.solutionCount || undefined} />
              <Field label="Файлов условия" value={summary.statementCount || undefined} />
              <Field label="Примеров" value={summary.sampleCount || undefined} />
              <Field label="Тестов с ответами" value={summary.testsWithAnswers} />
              <Field
                label="Тематика"
                value={summary.keywords.length > 0 ? summary.keywords.join(', ') : undefined}
              />
              {Object.entries(summary.notes).map(([key, value]) => (
                <Field key={key} label={key} value={value} />
              ))}
            </div>

            {summary.url && (
              <div className="muted small">
                Источник: <span className="mono">{summary.url}</span>
              </div>
            )}
          </details>

          {summary.groups.length > 0 && (
            <details className="details">
              <summary>Группы тестов — {summary.groups.length}</summary>

              <TableWrap>
                <table className="table">
                  <thead>
                    <tr>
                      <th>Группа</th>
                      <th>Тестов</th>
                      <th>Баллы</th>
                      <th>Зависит от</th>
                    </tr>
                  </thead>
                  <tbody>
                    {summary.groups.map((group) => (
                      <tr key={group.id}>
                        <td>
                          <strong>{group.id}</strong>
                        </td>
                        <td>{group.testCount}</td>
                        <td>{group.points ?? '—'}</td>
                        <td>{group.requires.length > 0 ? group.requires.join(', ') : '—'}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </TableWrap>
            </details>
          )}
        </>
      )}

      <NoticeList kind="warn" title="Замечания к пакету" items={pkg.warnings} />

      {pkg.isValid && pkg.warnings.length === 0 && (
        <Notice kind="ok">Пакет прочитан полностью, замечаний нет.</Notice>
      )}
    </section>
  );
}
