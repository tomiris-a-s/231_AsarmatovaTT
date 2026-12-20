// Конвертер пакетов задач. Задание 3.
// Главная страница: загрузить пакет, посмотреть сведения, выбрать формат,
// преобразовать и скачать результат.

import { useCallback, useEffect, useState } from 'react';
import { api } from '../api/client';
import type { Conversion, Format, Package, Target } from '../api/types';
import { DropZone } from './DropZone';
import { PackageCard } from './PackageCard';
import { useToasts } from './Toasts';
import {
  Busy,
  Empty,
  Notice,
  NoticeList,
  TableWrap,
  formatBytes,
  formatDate,
} from './common';

export function ConvertPage({ formats }: { formats: Format[] }) {
  const toasts = useToasts();

  const [pkg, setPackage] = useState<Package | null>(null);
  const [targets, setTargets] = useState<Target[]>([]);
  const [target, setTarget] = useState('');
  const [declaredFormat, setDeclaredFormat] = useState('');
  const [conversion, setConversion] = useState<Conversion | null>(null);
  const [history, setHistory] = useState<Conversion[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const [converting, setConverting] = useState(false);

  const readable = formats.filter((f) => f.canRead);

  const loadHistory = useCallback(async () => {
    try {
      setHistory(await api.conversions());
    } catch {
      // История не критична: оставляем прежнюю.
    }
  }, []);

  useEffect(() => {
    void loadHistory();
  }, [loadHistory]);

  async function upload(file: File) {
    setError(null);
    setConversion(null);
    setTargets([]);
    setTarget('');
    setUploading(true);

    try {
      const uploaded = await api.uploadPackage(file, declaredFormat);
      setPackage(uploaded);

      if (uploaded.isValid) {
        const available = await api.targets(uploaded.id);
        setTargets(available);
        setTarget(available.find((t) => t.allowed)?.format ?? '');
        toasts.ok(`Пакет прочитан как ${uploaded.format}`);
      } else {
        toasts.error('Пакет не прошёл проверку');
      }
    } catch (e) {
      setPackage(null);
      const text = e instanceof Error ? e.message : 'Не удалось загрузить пакет';
      setError(text);
      toasts.error(text);
    } finally {
      setUploading(false);
    }
  }

  async function convert() {
    if (!pkg || !target) return;

    setError(null);
    setConversion(null);
    setConverting(true);

    try {
      const result = await api.convert(pkg.id, target);
      setConversion(result.conversion);
      await loadHistory();
      toasts.ok(`Готово: ${result.conversion.fromFormat} → ${result.conversion.toFormat}`);
    } catch (e) {
      const text = e instanceof Error ? e.message : 'Преобразование не удалось';
      setError(text);
      toasts.error(text);
    } finally {
      setConverting(false);
    }
  }

  async function download(item: Conversion) {
    try {
      await api.download(item);
    } catch (e) {
      toasts.error(e instanceof Error ? e.message : 'Не удалось скачать файл');
    }
  }

  function clear() {
    setPackage(null);
    setTargets([]);
    setTarget('');
    setConversion(null);
    setError(null);
  }

  return (
    <div className="page">
      {!pkg && (
        <section className="card">
          <div className="step">
            <span className="step-number">1</span>
            <div>
              <h2>Загрузите пакет задачи</h2>
              <p className="muted">
                Пакет — ZIP-архив в одном из поддерживаемых форматов. Приложение разберёт его
                и проверит, прежде чем предлагать преобразование.
              </p>
            </div>
          </div>

          <DropZone busy={uploading} disabled={readable.length === 0} onFile={upload} />

          <div className="row">
            <label htmlFor="format-select">Формат пакета</label>
            <select
              id="format-select"
              value={declaredFormat}
              onChange={(e) => setDeclaredFormat(e.target.value)}
              disabled={readable.length === 0}
            >
              <option value="">определить автоматически</option>
              {readable.map((f) => (
                <option key={f.format} value={f.format}>
                  {f.format}
                </option>
              ))}
            </select>
            <span className="muted small">
              {declaredFormat === ''
                ? 'Формат будет определён по содержимому архива'
                : `Архив будет прочитан как ${declaredFormat}`}
            </span>
          </div>

          {readable.length === 0 && (
            <Notice kind="error">
              Нет ни одного модуля чтения. Администратор должен добавить модуль
              преобразования на вкладке «Модули».
            </Notice>
          )}
        </section>
      )}

      {error && !pkg && <Notice kind="error">{error}</Notice>}

      {pkg && <PackageCard pkg={pkg} onClear={clear} />}

      {pkg?.isValid && (
        <section className="card">
          <div className="step">
            <span className="step-number">2</span>
            <div>
              <h2>Выберите формат получателя</h2>
              <p className="muted">
                Закрытые направления видны с пояснением: права на конвертацию выдаёт
                администратор.
              </p>
            </div>
          </div>

          {targets.length === 0 ? (
            <Notice kind="warn">Нет модулей записи: преобразовывать некуда.</Notice>
          ) : (
            <>
              <div className="format-grid">
                {targets.map((t) => (
                  <button
                    key={t.format}
                    type="button"
                    className={`format-card${target === t.format ? ' selected' : ''}${
                      t.allowed ? '' : ' locked'
                    }`}
                    onClick={() => t.allowed && setTarget(t.format)}
                    disabled={!t.allowed}
                    aria-pressed={target === t.format}
                  >
                    <span className="format-name">{t.format}</span>
                    <span className="format-note">
                      {t.allowed ? `${pkg.format} → ${t.format}` : t.reason}
                    </span>
                    {!t.allowed && (
                      <span className="format-lock" aria-label="нет права">
                        <svg
                          width="13"
                          height="13"
                          viewBox="0 0 24 24"
                          fill="none"
                          stroke="currentColor"
                          strokeWidth="2"
                          strokeLinecap="round"
                          strokeLinejoin="round"
                          aria-hidden="true"
                        >
                          <rect x="4" y="11" width="16" height="9" rx="1.5" />
                          <path d="M8 11V8a4 4 0 0 1 8 0v3" />
                        </svg>
                      </span>
                    )}
                  </button>
                ))}
              </div>

              {targets.every((t) => !t.allowed) ? (
                <Notice kind="warn">
                  Вам не выдано ни одного права на преобразование этого пакета.
                </Notice>
              ) : (
                <button className="primary" onClick={convert} disabled={!target || converting}>
                  <Busy busy={converting}>
                    {converting ? 'Преобразование…' : `Преобразовать в ${target}`}
                  </Busy>
                </button>
              )}
            </>
          )}

          {error && <Notice kind="error">{error}</Notice>}

          {conversion && (
            <div className="result">
              <div className="step">
                <span className="step-number done">3</span>
                <div>
                  <h2>Готово</h2>
                  <p className="muted">
                    {conversion.fromFormat} → {conversion.toFormat},{' '}
                    {formatBytes(conversion.sizeBytes)}
                  </p>
                </div>
              </div>

              <button className="primary" onClick={() => download(conversion)}>
                Скачать {conversion.fileName}
              </button>

              <NoticeList kind="warn" title="Замечания конвертации" items={conversion.warnings} />

              <p className="muted small">
                Полный отчёт о переносе данных лежит внутри архива в файле
                <span className="mono"> conversion-report.txt</span>.
              </p>
            </div>
          )}
        </section>
      )}

      <section className="card">
        <h2>Готовые результаты</h2>

        {history.length === 0 ? (
          <Empty
            title="Пока ничего не преобразовано"
            hint="Здесь появятся архивы, которые можно скачать повторно."
          />
        ) : (
          <TableWrap>
            <table className="table">
              <thead>
                <tr>
                  <th>Файл</th>
                  <th>Преобразование</th>
                  <th>Размер</th>
                  <th>Когда</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {history.map((item) => (
                  <tr key={item.id}>
                    <td className="mono">{item.fileName}</td>
                    <td>
                      <span className="arrow-pair">
                        {item.fromFormat} <span aria-hidden="true">→</span> {item.toFormat}
                      </span>
                    </td>
                    <td>{formatBytes(item.sizeBytes)}</td>
                    <td className="small">{formatDate(item.createdAt)}</td>
                    <td className="right">
                      <button className="ghost" onClick={() => download(item)}>
                        Скачать
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
        )}
      </section>
    </div>
  );
}
